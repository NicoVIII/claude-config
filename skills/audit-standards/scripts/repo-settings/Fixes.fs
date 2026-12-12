/// The calls that change a repository. Nothing else in this tool writes.
module Fixes

open Domain

let private enableAnalysis feature (repo: string) =
    [ "api"; "-X"; "PATCH"; $"repos/{repo}"; "-f"; $"security_and_analysis[{feature}][status]=enabled" ]

/// Security updates refuse to switch on while the alerts they act on are off.
let private calls fix (repo: string) =
    match fix with
    | DeleteMergedBranches -> [ [ "api"; "-X"; "PATCH"; $"repos/{repo}"; "-F"; "delete_branch_on_merge=true" ] ]
    | EnableSecurityUpdates ->
        [ [ "api"; "-X"; "PUT"; $"repos/{repo}/vulnerability-alerts" ]
          [ "api"; "-X"; "PUT"; $"repos/{repo}/automated-security-fixes" ] ]
    | EnablePrivateReporting -> [ [ "api"; "-X"; "PUT"; $"repos/{repo}/private-vulnerability-reporting" ] ]
    | EnableSecretScanning -> [ enableAnalysis "secret_scanning" repo ]
    | EnablePushProtection -> [ enableAnalysis "secret_scanning_push_protection" repo ]
    | AddRuleset ->
        [ [ "api"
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
            "rules[][type]=non_fast_forward" ] ]

let apply (repo: Repo) fix =
    for call in calls fix repo.name do
        Gh.lines call |> ignore
