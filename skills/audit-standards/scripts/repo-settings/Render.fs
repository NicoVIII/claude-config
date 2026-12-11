/// The report, and the only place domain values become text.
module Render

open Domain

let private ruleText =
    function
    | BlocksForcePush -> "force pushes"
    | BlocksDeletion -> "deletion"
    | RequiresPullRequest -> "pull requests"
    | RequiresChecks _ -> "required checks"
    | OtherRule -> "another rule"

let private gapText =
    function
    | KeepsMergedBranches -> "merged branches are not deleted automatically"
    | Unprotected -> "default branch allows force pushes and deletion"
    | PartlyProtected missing ->
        let allowed = missing |> List.map ruleText |> String.concat " and "
        $"default branch allows {allowed}, although the repository has rulesets"
    | Bypassable ruleset -> $"ruleset \"{ruleset}\" has bypass actors"
    | NoPullRequestRequired -> "released 1.0 or later, but pull requests are not required"
    | NoCheckRequired -> "released 1.0 or later, but no status check is required"
    | ChecksMayBeOutdated -> "required checks do not need an up-to-date branch"
    | VersionInCheckName check -> $"required check \"{check}\" seems to carry a tool version in its name"

let private fixText =
    function
    | DeleteMergedBranches -> "merged branches are now deleted automatically"
    | AddRuleset -> "added a ruleset against force pushes and deletion"

let fixApplied (repo: Repo) fix =
    printfn "fixed: %s: %s" repo.name (fixText fix)

let private coverage repo =
    match repo.branch with
    | Public _ -> ""
    | Private -> " (private: rulesets not checked)"
    | NoCommits -> " (no commits: rulesets not checked)"

let private gapLine gap =
    match fixFor gap with
    | Some _ -> printfn "  gap (--fix): %s" (gapText gap)
    | None -> printfn "  gap (by hand): %s" (gapText gap)

let report (judged: (Repo * Gap list) list) =
    for repo, gaps in judged |> List.sortBy (fun (repo, _) -> repo.name) do
        let verdict = if List.isEmpty gaps then ": ok" else ""
        printfn "%s%s%s" repo.name verdict (coverage repo)
        List.iter gapLine gaps
