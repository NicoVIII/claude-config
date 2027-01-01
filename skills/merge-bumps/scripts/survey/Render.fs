/// The survey format, and the only place domain values become text.
///
/// The strings below are the vocabulary SKILL.md classifies on — changing one
/// here is changing that contract.
module Render

open System
open Domain

let private botText =
    function
    | Dependabot -> "dependabot"
    | Renovate -> "renovate"

let private methodText =
    function
    | Squash -> "squash"
    | Merge -> "merge"
    | Rebase -> "rebase"

let private levelText =
    function
    | Patch -> "patch"
    | Minor -> "minor"
    | Major -> "major"
    | Unclear why -> $"unclear({why})"

let private ciText =
    function
    | Green -> "green"
    | Pending -> "pending"
    | Red _ -> "red"
    | NoChecks -> "none"

let private mergeText =
    function
    | Clean -> "clean"
    | Dirty -> "dirty"
    | Blocked -> "blocked"
    | Behind -> "behind"
    | Unstable -> "unstable"
    | Draft -> "draft"
    | OtherState other -> other.ToLowerInvariant()

let private filesText =
    function
    | Manifest -> "manifest"
    | LockOnly names -> $"""lock-only({String.concat " " names})"""

let private refreshText (now: DateTimeOffset) (refresh: Refresh option) =
    match refresh |> Option.map (Ages.verdict now) with
    | None -> "no"
    | Some(Ready days) -> $"ready({days}d)"
    | Some(Young days) -> $"young({days}d)"
    | Some(Unknown why) -> $"unknown({why})"

let private releaseText =
    function
    | ReleasedAt date -> $"""released {date.UtcDateTime.ToString "yyyy-MM-dd HH:mm"} UTC"""
    | NoDate why -> $"no release date: {why}"

let private rangeText =
    function
    | LockedAt versions -> $"""lockfile now at {String.concat ", " versions}"""
    | MovedInSome(moved, lockfiles) -> $"moved in only {moved} of {lockfiles} changed lockfiles"
    | NotMoved -> "lockfile did not move"
    | NotRead lockfiles -> $"""lockfile not read ({String.concat " " lockfiles})"""

let private pr (now: DateTimeOffset) (item: Pr) =
    printfn ""

    printfn
        "PR #%d  BOT=%s  LEVEL=%s  CI=%s  MERGE=%s  FILES=%s  REFRESH=%s"
        item.number
        (botText item.bot)
        (levelText item.level)
        (ciText item.ci)
        (mergeText item.merge)
        (filesText item.files)
        (refreshText now item.refresh)

    printfn "  head: %s" item.head
    printfn "  title: %s" item.title

    for bump in item.bumps do
        printfn "  bump: %s %s -> %s (%s)" bump.name bump.fromVersion bump.toVersion (levelText bump.level)

    for bump in item.missing do
        printfn "  missing: %s %s" bump.name bump.toVersion

    for name, lock in item.ranges do
        printfn "  range: %s %s" name (rangeText lock)

    match item.refresh with
    | Some(Arrivals arrivals) ->
        for arrival in arrivals do
            printfn "  arrives: %s %s %s" arrival.package arrival.version (releaseText arrival.release)
    | Some(Unread _)
    | None -> ()

    match item.ci with
    | Red failing ->
        for name, url in failing do
            printfn "  failing: %s%s" name (url |> Option.map (fun url -> $" {url}") |> Option.defaultValue "")
    | Green
    | Pending
    | NoChecks -> ()

    match item.supersededBy with
    | Some other -> printfn "  superseded-by: #%d" other
    | None -> ()

    for link in item.notes do
        printfn "  notes: %s" link

let report (now: DateTimeOffset) (method: Method) (prs: Pr list) =
    printfn "merge-method: %s" (methodText method)
    prs |> List.sortBy (fun item -> item.number) |> List.iter (pr now)
