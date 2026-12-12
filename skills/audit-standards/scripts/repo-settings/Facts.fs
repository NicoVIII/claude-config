/// The queries that read a repository's settings.
module Facts

open Domain

let private repoFields =
    "nameWithOwner,visibility,isFork,isArchived,description,defaultBranchRef,deleteBranchOnMerge"

let currentRepo () =
    Gh.decode<Wire.Repo> [ "repo"; "view"; "--json"; repoFields ]

/// Every repository of the logged-in account, forks and archived ones left out.
let allRepos () =
    Gh.decode<Wire.Repo list>
        [ "repo"; "list"; "--source"; "--no-archived"; "--limit"; string Gh.limit; "--json"; repoFields ]
    |> Gh.guardTruncation "repositories"

let private rulesFilter =
    "[.[]|{type,ruleset_id,strict:(.parameters.strict_required_status_checks_policy // false),approvals:(.parameters.required_approving_review_count // 0),contexts:[.parameters.required_status_checks[]?.context]}]"

let private rule (wire: Wire.Rule) =
    match wire.``type`` with
    | "deletion" -> BlocksDeletion
    | "non_fast_forward" -> BlocksForcePush
    | "pull_request" -> RequiresPullRequest wire.approvals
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

/// GitHub hides `security_and_analysis` from a reader without admin access,
/// and sends none for a private repository without a paid plan. Without the
/// guard every feature would read as switched off.
let private securityFilter =
    "(.security_and_analysis // error(\"security_and_analysis is hidden: admin access is needed\"))|{secret_scanning:.secret_scanning.status,push_protection:.secret_scanning_push_protection.status}"

let private switchedOn (repo: string) endpoint =
    (Gh.decode<Wire.Switch> [ "api"; $"repos/{repo}/{endpoint}" ]).enabled

let private publicSecurity (repo: string) =
    let security = Gh.decode<Wire.Security> [ "api"; $"repos/{repo}"; "--jq"; securityFilter ]

    { privateReporting = switchedOn repo "private-vulnerability-reporting"
      secretScanning = security.secret_scanning = "enabled"
      pushProtection = security.push_protection = "enabled" }

let read (wire: Wire.Repo) : Repo =
    let repo = wire.nameWithOwner

    { name = repo
      description = wire.description
      deletesMergedBranches = wire.deleteBranchOnMerge
      securityUpdates = switchedOn repo "automated-security-fixes"
      visibility =
        match wire.visibility, wire.defaultBranchRef with
        | "PUBLIC", Some { name = branch } when branch <> "" -> Public(publicSecurity repo, Some(defaultBranch repo branch))
        | "PUBLIC", _ -> Public(publicSecurity repo, None)
        | "PRIVATE", _ -> Private
        | other, _ -> Gh.fail $"{repo} has the visibility {other}, which the standard has no rule for" }
