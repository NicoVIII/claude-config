/// The queries that read a repository's settings.
module Facts

open Domain

let private repoFields =
    "nameWithOwner,visibility,isFork,isArchived,defaultBranchRef,deleteBranchOnMerge"

let currentRepo () =
    Gh.decode<Wire.Repo> [ "repo"; "view"; "--json"; repoFields ]

/// Every repository of the logged-in account, forks and archived ones left out.
let allRepos () =
    Gh.decode<Wire.Repo list>
        [ "repo"; "list"; "--source"; "--no-archived"; "--limit"; string Gh.limit; "--json"; repoFields ]
    |> Gh.guardTruncation "repositories"

let private rulesFilter =
    "[.[]|{type,ruleset_id,strict:(.parameters.strict_required_status_checks_policy // false),contexts:[.parameters.required_status_checks[]?.context]}]"

let private rule (wire: Wire.Rule) =
    match wire.``type`` with
    | "deletion" -> BlocksDeletion
    | "non_fast_forward" -> BlocksForcePush
    | "pull_request" -> RequiresPullRequest
    | "required_status_checks" -> RequiresChecks(wire.strict, wire.contexts)
    | _ -> OtherRule

let private bypassable (repo: string) (rules: Wire.Rule list) =
    rules
    |> List.map (fun rule -> rule.ruleset_id)
    |> List.distinct
    |> List.map (fun id -> Gh.decode<Wire.Ruleset> [ "api"; $"repos/{repo}/rulesets/{id}" ])
    |> List.filter (fun ruleset -> not ruleset.bypass_actors.IsEmpty)
    |> List.map (fun ruleset -> ruleset.name)

let private defaultBranch (repo: string) (branch: string) =
    let rules =
        Gh.decode<Wire.Rule list>
            [ "api"; $"repos/{repo}/rules/branches/{branch}?per_page=100"; "--jq"; rulesFilter ]

    { rules = List.map rule rules
      rulesetCount = List.length (Gh.decode<Wire.RulesetRef list> [ "api"; $"repos/{repo}/rulesets?per_page=100" ])
      bypassable = bypassable repo rules
      tags =
        Gh.decode<Wire.Tag list> [ "api"; "--paginate"; $"repos/{repo}/tags?per_page=100" ]
        |> List.map (fun tag -> tag.name) }

let read (wire: Wire.Repo) : Repo =
    { name = wire.nameWithOwner
      deletesMergedBranches = wire.deleteBranchOnMerge
      branch =
        match wire.visibility, wire.defaultBranchRef with
        | "PUBLIC", Some { name = branch } when branch <> "" -> Public(defaultBranch wire.nameWithOwner branch)
        | "PUBLIC", _ -> NoCommits
        | "PRIVATE", _ -> Private
        | other, _ -> Gh.fail $"{wire.nameWithOwner} has the visibility {other}, which the standard has no rule for" }
