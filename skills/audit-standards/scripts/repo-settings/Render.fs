/// The report, and the only place domain values become text.
module Render

open Domain

let private ruleText =
    function
    | BlocksForcePush -> "force pushes"
    | BlocksDeletion -> "deletion"
    | RequiresPullRequest _ -> "pull requests"
    | RequiresChecks _ -> "required checks"
    | OtherRule -> "another rule"

let private gapText =
    function
    | KeepsMergedBranches -> "merged branches are not deleted automatically"
    | NoDescription -> "no description"
    | FillerDescription opener -> $"description opens with \"{opener}\" instead of saying what the repository is"
    | Unprotected -> "default branch allows force pushes and deletion"
    | PartlyProtected missing ->
        let allowed = missing |> List.map ruleText |> String.concat " and "
        $"default branch allows {allowed}, although the repository has rulesets"
    | Bypassable ruleset -> $"ruleset \"{ruleset}\" has bypass actors"
    | ApprovalsRequired count -> $"pull requests need {count} approval(s), which a sole maintainer cannot give"
    | NoPullRequestRequired -> "released 1.0 or later, but pull requests are not required"
    | NoCheckRequired -> "released 1.0 or later, but no status check is required"
    | ChecksMayBeOutdated -> "required checks do not need an up-to-date branch"
    | VersionInCheckName check -> $"required check \"{check}\" seems to carry a tool version in its name"
    | NoSecurityUpdates -> "Dependabot security updates are off"
    | NoPrivateReporting -> "private vulnerability reporting is off"
    | NoSecretScanning -> "secret scanning is off"
    | NoPushProtection -> "push protection is off"

let private fixText =
    function
    | DeleteMergedBranches -> "merged branches are now deleted automatically"
    | AddRuleset -> "added a ruleset against force pushes and deletion"
    | EnableSecurityUpdates -> "Dependabot alerts and security updates are now on"
    | EnablePrivateReporting -> "private vulnerability reporting is now on"
    | EnableSecretScanning -> "secret scanning is now on"
    | EnablePushProtection -> "push protection is now on"

let fixApplied (repo: Repo) fix =
    printfn "fixed: %s: %s" repo.name (fixText fix)

let private coverage repo =
    match repo.visibility with
    | Public(_, Some _) -> ""
    | Public(_, None) -> " (no commits: rulesets not checked)"
    | Private -> " (private: rulesets, private reporting and secret scanning not checked)"

let private gapLine gap =
    match fixFor gap with
    | Some _ -> printfn "  gap (--fix): %s" (gapText gap)
    | None -> printfn "  gap (by hand): %s" (gapText gap)

/// What the standard asks for and no setting answers. A rule this tool starts
/// to judge leaves the list.
let private leftToReader =
    [ "whether the description matches the README's opening sentence"
      "whether the website field is set where there is a site"
      "whether Discussions, the wiki and Projects are off unless the repository uses them"
      "a SECURITY.md of the repository's own; without one it gets the shared policy"
      "whether the required check is the job that runs `just check`"
      "deviations the repository declares" ]

let private limits () =
    printfn ""
    printfn "left to you:"
    leftToReader |> List.iter (printfn "  %s")
    printfn "\"1.0\" is read from tags like v1.2.0, not from per-package tags"

let report (judged: (Repo * Gap list) list) =
    for repo, gaps in judged |> List.sortBy (fun (repo, _) -> repo.name) do
        let verdict = if List.isEmpty gaps then ": ok" else ""
        printfn "%s%s%s" repo.name verdict (coverage repo)
        List.iter gapLine gaps

    limits ()
