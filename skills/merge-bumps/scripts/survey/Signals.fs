/// The queries that turn the current repo's open bot PRs into facts.
module Signals

open System
open System.IO
open System.Text.RegularExpressions
open Domain

let private repoQuery =
    [ "repo"; "view"; "--json"; "squashMergeAllowed,mergeCommitAllowed,rebaseMergeAllowed" ]

/// Squash, then merge, then rebase — first one the repo allows. A repo allowing
/// none would leave every safe PR unmergeable, which is a setup problem worth
/// stopping on rather than reporting per PR.
let mergeMethod () =
    let allowed = Gh.decode<Wire.MergeMethods> repoQuery

    if allowed.squashMergeAllowed then Squash
    elif allowed.mergeCommitAllowed then Merge
    elif allowed.rebaseMergeAllowed then Rebase
    else Gh.fail "this repo allows no merge method; nothing here can be merged"

let private author =
    function
    | Dependabot -> "app/dependabot"
    | Renovate -> "app/renovate"

/// Deliberately without `body`: bot bodies embed whole release notes, and one
/// repo's bulk list came back at 106KB of them (fd9763a). Bodies are fetched
/// one PR at a time instead.
let private openPullsOf (bot: Bot) =
    Gh.decode<Wire.Pull list>
        [ "pr"
          "list"
          "--author"
          author bot
          "--state"
          "open"
          "--limit"
          string Gh.limit
          "--json"
          "number,title,headRefOid,baseRefName,statusCheckRollup" ]
    |> Gh.guardTruncation $"{author bot} PRs"
    |> List.map (fun pull -> bot, pull)

/// Asked per bot because `gh pr list` takes one author.
let openPulls () =
    List.collect openPullsOf [ Dependabot; Renovate ]

/// The dotted name belongs to a `.devcontainer.json` at the root.
let private devcontainerLocks =
    [ "devcontainer-lock.json"; ".devcontainer-lock.json" ]

/// Named rather than derived: every ecosystem spells its manifest differently
/// (a github-actions bump edits a workflow, a docker bump a Dockerfile), so a
/// manifest allowlist would report half the ecosystems as lockfile-only. A lock
/// file this does not know lands in Manifest, and Render prints the file names
/// alongside the verdict so the misreading is visible rather than silent.
let private lockfiles =
    set
        [ yield! devcontainerLocks
          "package-lock.json"
          "npm-shrinkwrap.json"
          "yarn.lock"
          "pnpm-lock.yaml"
          "bun.lock"
          "bun.lockb"
          "Cargo.lock"
          "poetry.lock"
          "uv.lock"
          "Pipfile.lock"
          "composer.lock"
          "Gemfile.lock"
          "go.sum"
          "packages.lock.json"
          "paket.lock"
          "gradle.lockfile"
          "mix.lock"
          "pubspec.lock"
          "flake.lock"
          "mise.lock"
          GleamLock.fileName ]

let private isLockfile (name: string) = Set.contains name lockfiles

let private changedFiles (number: int) =
    match Gh.lines [ "pr"; "diff"; string number; "--name-only" ] with
    | [] -> Gh.fail $"PR #{number} has an empty diff"
    | changed -> changed

let private files (changed: string list) =
    if List.forall isLockfile changed then LockOnly changed else Manifest

let private gleamChanges (diff: Lazy<string>) (changed: string list) =
    if List.contains GleamLock.fileName changed then
        Some(GleamLock.changes diff.Value)
    else
        None

/// Asked only where a stale body could pass for an ordinary bump. A refresh is
/// judged by what its diff brings in, and Renovate rewrites its body with its
/// branch.
let private missing (diff: Lazy<string>) bot files (refresh: Refresh option) bumps =
    match bot, files, refresh with
    | Dependabot, LockOnly _, None -> Bumps.missingFrom diff.Value bumps
    | _ -> []

/// Only Gleam's lockfile can be dated. Everything else a refresh touches makes
/// its age unknown, which keeps it from being merged unchecked.
let private datedRefresh released (changed: string list) (gleam: GleamLock.Changes option) =
    match changed |> List.filter ((<>) GleamLock.fileName) |> List.distinct, gleam with
    | [], Some({ unread = [] } as changes) ->
        GleamLock.arrivals changes
        |> List.map (fun package ->
            { package = package.name
              version = package.version
              release =
                if package.source = "hex" then
                    released package.name package.version
                else
                    NoDate $"comes from {package.source}, not hex" })
        |> Arrivals
    | [], Some { unread = line :: _ } -> Unread $"cannot read the {GleamLock.fileName} line {line.Trim()}"
    | [], None -> Unread "the diff names no lockfile"
    | others, _ -> Unread(String.concat " " others)

let private rangeLock (changed: string list) (gleam: GleamLock.Changes option) (bump: Bump) =
    let locked =
        gleam
        |> Option.map GleamLock.arrivals
        |> Option.defaultValue []
        |> List.filter (fun package -> package.name = bump.name)
        |> List.map (fun package -> package.version)

    let others =
        changed
        |> List.filter (fun name -> isLockfile name && name <> GleamLock.fileName)
        |> List.distinct

    let lockfiles =
        changed |> List.filter ((=) GleamLock.fileName) |> List.length

    let moved =
        gleam
        |> Option.map (GleamLock.lockfilesMoving bump.name)
        |> Option.defaultValue 0

    match others with
    | _ :: _ -> NotRead others
    | [] when moved = 0 -> NotMoved
    | [] when moved < lockfiles -> MovedInSome(moved, lockfiles)
    | [] -> LockedAt locked

/// Bot bodies are markdown with raw HTML mixed in, so a URL ends at a
/// quote or angle bracket as readily as at whitespace — without those, the
/// first real run captured `.../releases">actions/setup-dotnet's`.
let private notesPattern =
    Regex("""https://[^\s)\]"'<>]*(?:releases|changelog|CHANGELOG)[^\s)\]"'<>]*""", RegexOptions.IgnoreCase)

/// Release notes if the body links any, else the project homepages off the
/// dependency lines — the plain link grep only ever surfaced those homepages on
/// one repo's PRs (6a89d40), so both are worth carrying.
let private notes (body: string) (bumps: Bump list) =
    match notesPattern.Matches body |> Seq.map (fun hit -> hit.Value) |> Seq.distinct |> Seq.truncate 3 |> Seq.toList with
    | [] -> bumps |> List.choose (fun bump -> bump.home) |> List.distinct |> List.truncate 3
    | links -> links

/// GitHub computes mergeability lazily: the first request for it only schedules
/// the work and answers UNKNOWN. Asking once per PR is what SKILL.md used to
/// prescribe, and it reported UNKNOWN for every PR in the first repo this was
/// run against — so ask again until GitHub has an answer.
let private mergeStateAttempts = 4
let private mergeStateWait = 1500

let rec private mergeState attempt (number: int) =
    let answer =
        (Gh.decode<Wire.Mergeability> [ "pr"; "view"; string number; "--json"; "mergeStateStatus" ])
            .mergeStateStatus

    if answer = "UNKNOWN" && attempt < mergeStateAttempts then
        System.Threading.Thread.Sleep mergeStateWait
        mergeState (attempt + 1) number
    else
        MergeState.parse answer

/// What a PR moves, and, where it is a lockfile refresh, the versions it brings
/// in. A Dependabot bump of a devcontainer feature is one too: its lockfile takes
/// in the newest version of every other feature as well.
let private content released (bot: Bot) (body: string) (title: string) changed gleam =
    let refresh () = Some(datedRefresh released changed gleam)

    match bot with
    | Dependabot when changed |> List.exists (fun name -> List.contains name devcontainerLocks) -> Bumps.parse body title, refresh ()
    | Dependabot -> Bumps.parse body title, None
    | Renovate ->
        match RenovateBody.parse body with
        | RenovateBody.Updates bumps -> bumps, None
        | RenovateBody.LockfileRefresh ->
            gleam |> Option.map GleamLock.bumps |> Option.defaultValue [], refresh ()

/// One PR's facts, minus supersession — that one needs every other PR's bumps
/// and so is resolved once they are all in. `released` dates a hex package.
let survey (released: string -> string -> Release) (bot: Bot, pull: Wire.Pull) =
    let body =
        (Gh.decode<Wire.Body> [ "pr"; "view"; string pull.number; "--json"; "body" ]).body

    let paths = changedFiles pull.number
    let changed = paths |> List.map Path.GetFileName
    let diff = lazy (Gh.text [ "pr"; "diff"; string pull.number ])
    let gleam = gleamChanges diff changed
    let bumps, refresh = content released bot body pull.title changed gleam
    let files = files changed

    { number = pull.number
      bot = bot
      head = pull.headRefOid
      baseBranch = pull.baseRefName
      title = pull.title
      level = Bumps.worst bumps
      bumps = bumps
      merge = mergeState 1 pull.number
      ci = Checks.verdict pull.statusCheckRollup
      files = files
      changed = paths
      missing = missing diff bot files refresh bumps
      refresh = refresh
      ranges =
        bumps
        |> List.filter RenovateBody.isRange
        |> List.map (fun bump -> bump.name, rangeLock changed gleam bump)
      supersededBy = None
      notes = notes body bumps }

/// gh prints a path with special characters quoted and escaped, as git does. The
/// API would not find that one, so it counts as still there.
let private isGone (branch: string) (path: string) =
    let escaped = path.Split '/' |> Array.map Uri.EscapeDataString |> String.concat "/"

    not (path.StartsWith '"')
    && Gh.decodeTolerating<Wire.Content>
        "HTTP 404"
        [ "api"
          $"repos/{{owner}}/{{repo}}/contents/{escaped}?ref={Uri.EscapeDataString branch}" ]
       |> Option.isNone

/// Among Dependabot's bumps only. Renovate moves its own branch on to a newer
/// version, so two of its PRs on one package are a minor and a major kept apart,
/// and it never proposes a version again once its PR was closed. A refresh holds
/// many packages: being ahead on one replaces nothing. Neither does a PR
/// known to lack a bump it names, which only a lock-only one is checked for, nor
/// one for another base branch.
let resolveSupersedes (prs: Pr list) =
    let competes (pr: Pr) =
        pr.bot = Dependabot && pr.refresh.IsNone

    let contender (pr: Pr) : Bumps.Contender =
        { number = pr.number
          files = pr.changed
          bumps = pr.bumps }

    let replacements =
        prs |> List.filter (fun pr -> competes pr && pr.missing.IsEmpty)

    prs
    |> List.map (fun pr ->
        if competes pr then
            let rivals =
                replacements
                |> List.filter (fun other -> other.number <> pr.number && other.baseBranch = pr.baseBranch)
                |> List.map contender

            { pr with
                supersededBy = Bumps.supersededBy (isGone pr.baseBranch) rivals (contender pr) }
        else
            pr)
