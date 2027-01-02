/// How far a version moved, and what a Dependabot PR bumps, out of its prose.
///
/// Pure, so it carries tests: both regressions the run log records (nuget's
/// `Updated [x]` phrasing, pre-1.0 minors read as minor) landed here.
module Bumps

open System
open System.Text.RegularExpressions
open Domain

/// Dependabot's own phrasings for one dependency line. npm-style bodies say
/// ``Updates `x` from A to B``, nuget-style say `Updated [x](url) from A to B`,
/// and the title says `Bump x from A to B` — the last is the fallback for a PR
/// whose body is release notes only.
let private bodyPattern =
    Regex(
        @"^\s*Update[sd]\s+(?:`(?<name>[^`]+)`|\[(?<name>[^\]]+)\]\((?<home>[^)]*)\)|(?<name>\S+))\s+from\s+(?<from>\S+)\s+to\s+(?<to>\S+)",
        RegexOptions.Multiline
    )

let private titlePattern =
    Regex(@"\bbump\s+(?:`(?<name>[^`]+)`|(?<name>\S+))\s+from\s+(?<from>\S+)\s+to\s+(?<to>\S+)", RegexOptions.IgnoreCase)

/// The version without what may stand in front of it: a tag's own name
/// (`read-versions/v0.1.0`), a one-sided range's operator, a `v`.
let private bare (version: string) =
    (version.Split '/' |> Array.last).TrimStart('^', '~', '=', 'v')

/// A version's (major, minor), tolerating a prefix, a pre-release suffix and
/// a missing minor. None where either component is not a number, which is what
/// makes an exotic version Unclear rather than silently Patch.
let private majorMinor (version: string) =
    let core = (bare version).Split([| '-'; '+' |]).[0]
    let parts = core.Split '.'

    let part index =
        if index >= parts.Length then Some 0
        else
            match Int32.TryParse parts[index] with
            | true, value -> Some value
            | _ -> None

    match part 0, part 1 with
    | Some major, Some minor -> Some(major, minor)
    | _ -> None

let level (fromVersion: string) (toVersion: string) =
    match majorMinor fromVersion, majorMinor toVersion with
    | Some(fromMajor, fromMinor), Some(toMajor, toMinor) ->
        if fromMajor <> toMajor then Major
        elif fromMajor = 0 && fromMinor <> toMinor then Major
        elif fromMinor <> toMinor then Minor
        else Patch
    | _ -> Unclear $"cannot compare {fromVersion} -> {toVersion}"

/// Sortable form of a version, for deciding which of two PRs on one dependency
/// is the survivor. Shorter lists compare below longer ones with equal prefixes,
/// which is the wanted order for `1.2` against `1.2.1`. None for what has no
/// order, a digest or a two-sided range: ranking one would close a PR at random.
let private ordinal (version: string) =
    match majorMinor version with
    | None -> None
    | Some _ ->
        (bare version).Split([| '-'; '+' |]).[0].Split '.'
        |> Array.toList
        |> List.map (fun part ->
            match Int32.TryParse part with
            | true, value -> value
            | _ -> -1)
        |> Some

/// Prose runs the version into the sentence around it often enough to matter.
let private trimVersion (version: string) = version.Trim([| '.'; ','; ';'; ')'; '`' |])

let private matches (pattern: Regex) (text: string) =
    pattern.Matches text
    |> Seq.map (fun hit ->
        let group (name: string) =
            let value = hit.Groups[name]
            if value.Success && value.Value <> "" then Some value.Value else None

        let fromVersion = trimVersion hit.Groups["from"].Value
        let toVersion = trimVersion hit.Groups["to"].Value

        { name = hit.Groups["name"].Value
          fromVersion = fromVersion
          toVersion = toVersion
          level = level fromVersion toVersion
          home = group "home" })
    |> Seq.distinctBy (fun bump -> bump.name, bump.fromVersion, bump.toVersion)
    |> Seq.toList

/// The body is authoritative for a grouped PR — the title only names the group.
/// Falling back to the title costs nothing when the body already answered.
let parse (body: string) (title: string) =
    match matches bodyPattern body with
    | [] -> matches titlePattern title
    | found -> found

/// Worst member wins, and a PR nothing parsed out of is Unclear rather than
/// absent — a bump level this cannot state must not read as a safe one.
let worst (bumps: Bump list) =
    bumps
    |> List.sortBy (fun bump -> Level.rank bump.level)
    |> List.tryHead
    |> Option.map (fun bump -> bump.level)
    |> Option.defaultValue (Unclear "no bump found in the body or title")

/// Whether a line names this version, and not one it is only a part of: 1.2.1
/// stands inside 11.2.1 and 1.2.10. A suffix is let through, 1.2.1-beta with it:
/// Bundler writes a precompiled gem as 1.2.1-x86_64-linux.
let private names (version: string) (line: string) =
    Regex.IsMatch(line, $@"(?<![0-9.]){Regex.Escape(bare version)}(?![0-9A-Za-z]|\.[0-9])")

let private namesAnyVersion (line: string) = Regex.IsMatch(line, @"[0-9]\.[0-9]")

/// The bumps the diff does not hold. A Dependabot body can name a bump the
/// committed diff no longer contains (fd9763a). Judged by the version alone:
/// several lockfiles put the package's name on another line, which the diff then
/// shows as unchanged or not at all. What has no comparable version is left out:
/// its level flags it, and a lockfile writes a commit longer than the body does.
let missingFrom (diff: string) (bumps: Bump list) =
    let changed (sign: char) =
        diff.Split '\n'
        |> Array.filter (fun line -> line.StartsWith sign && not (line.StartsWith $"{String(sign, 3)} "))

    let added = changed '+'
    let removed = changed '-'

    /// The fixed version was in the lockfile already, so the vulnerable copy
    /// only goes away.
    let dropped (bump: Bump) =
        not (Array.exists namesAnyVersion added)
        && Array.exists (names bump.fromVersion) removed

    bumps
    |> List.filter (fun bump ->
        not bump.level.IsUnclear
        && not (Array.exists (names bump.toVersion) added)
        && not (dropped bump))

/// Whether moving to `target` replaces moving from `from` to `our`. A major
/// replaces only another major: the smaller step stays wanted however the major
/// turns out. Judged by the first number, as Dependabot sorts its groups, and
/// not by Level, to which 0.27 -> 0.28 is a major too.
let private overtakes (from: int list) (our: int list) (target: int list) =
    target >= our
    && (List.head target = List.head our || List.head our <> List.head from)

/// The version `theirs` takes our dependency to, where that makes our bump
/// redundant. Only from the same version: another one belongs to another project
/// in the repository. Every such entry has to do so, and the lowest counts.
let private replacement (theirs: Bump list) (ours: Bump) =
    let targets =
        theirs
        |> List.filter (fun their -> their.name = ours.name && their.fromVersion = ours.fromVersion)
        |> List.map (fun their -> ordinal their.toVersion)

    match ordinal ours.fromVersion, ordinal ours.toVersion with
    | Some from, Some our when
        not (List.isEmpty targets)
        && targets |> List.forall (Option.exists (overtakes from our))
        ->
        Some(our, targets |> List.choose id |> List.min)
    | _ -> None

/// An open PR, as far as it decides whether another one is redundant.
type Contender =
    { number: int
      files: string list
      bumps: Bump list }

/// Compared as written, since a pre-release ranks level with its release.
let private holds (bumps: Bump list) (wanted: Bump) =
    let same =
        bumps
        |> List.filter (fun bump -> bump.name = wanted.name && bump.fromVersion = wanted.fromVersion)

    not (List.isEmpty same)
    && same |> List.forall (fun bump -> bump.toVersion = wanted.toVersion)

/// What a project keeps when the directory it lies in is renamed.
let private place (path: string) =
    path.Split '/' |> Array.rev |> Array.truncate 2

/// Whether `other` edits all that `ours` does, to the same versions. Dependabot
/// opens one PR per directory for the same bump, and closing one of those would
/// lose it. A file may be gone from the base branch only where `other` edits it
/// at its new path.
let private repeats (isGone: string -> bool) (other: Contender) (ours: Contender) =
    let edits (file: string) =
        List.contains file other.files
        || (other.files |> List.exists (fun theirs -> place theirs = place file)
            && isGone file)

    ours.bumps |> List.forall (holds other.bumps) && ours.files |> List.forall edits

/// The open PR that makes this one redundant. A superseded PR gets closed, so
/// its replacement has to cover every bump in it, and either be ahead on at
/// least one or repeat it. Of two that repeat each other the newer one stays, so
/// that never both are closed. The furthest-ahead rival wins when several
/// qualify, and the newest of those.
let supersededBy (isGone: string -> bool) (others: Contender list) (ours: Contender) =
    others
    |> List.choose (fun other ->
        let replaced = ours.bumps |> List.choose (replacement other.bumps)

        let coversAll =
            not (List.isEmpty ours.bumps)
            && List.length replaced = List.length ours.bumps

        let isAhead = replaced |> List.exists (fun (our, target) -> target > our)

        let standsIn () =
            repeats isGone other ours
            && (other.number > ours.number || not (repeats isGone ours other))

        if coversAll && (isAhead || standsIn ()) then
            Some(replaced |> List.map snd, other.number)
        else
            None)
    |> List.sortDescending
    |> List.tryHead
    |> Option.map snd
