/// The calls that change a repository. Nothing else in this tool writes.
module Fixes

open Domain

let private call fix (repo: string) =
    match fix with
    | DeleteMergedBranches -> [ "api"; "-X"; "PATCH"; $"repos/{repo}"; "-F"; "delete_branch_on_merge=true" ]
    | AddRuleset ->
        [ "api"
          "-X"
          "POST"
          $"repos/{repo}/rulesets"
          "-f"
          "name=Default"
          "-f"
          "target=branch"
          "-f"
          "enforcement=active"
          "-f"
          "conditions[ref_name][include][]=~DEFAULT_BRANCH"
          "-F"
          "conditions[ref_name][exclude][]"
          "-f"
          "rules[][type]=deletion"
          "-f"
          "rules[][type]=non_fast_forward" ]

let apply (repo: Repo) fix =
    Gh.lines (call fix repo.name) |> ignore
