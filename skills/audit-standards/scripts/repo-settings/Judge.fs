/// Where a repository departs from the standard. Pure.
module Judge

open System.Text.RegularExpressions
open Domain

/// Pre-releases of 1.0 don't count, and neither do a monorepo's per-package
/// tags (`scrut-v1.2.0`), which version a package and not the repository.
let private stableTag = Regex @"^v?[1-9]\d*\.\d+(\.\d+)?$"

/// `build (ubuntu-latest, 10.0.201)`: renamed by the next toolchain bump.
let private version = Regex @"\d+\.\d+"

let private fillers = [ "This project"; "This repository" ]

let private descriptionGaps (description: string) =
    let description = description.Trim()

    if description = "" then
        [ NoDescription ]
    else
        fillers
        |> List.filter (fun filler -> description.StartsWith(filler, System.StringComparison.OrdinalIgnoreCase))
        |> List.map FillerDescription

let private protectionGaps branch =
    match [ BlocksForcePush; BlocksDeletion ] |> List.except branch.rules with
    | [] -> []
    | _ when branch.rulesetCount = 0 -> [ Unprotected ]
    | missing -> [ PartlyProtected missing ]

/// Several rulesets may each ask for approvals; GitHub applies the strictest.
let private approvalGaps branch =
    let approvals =
        branch.rules
        |> List.choose (function
            | RequiresPullRequest approvals when approvals > 0 -> Some approvals
            | _ -> None)

    match approvals with
    | [] -> []
    | _ -> [ ApprovalsRequired(List.max approvals) ]

let private checkNames branch =
    branch.rules
    |> List.collect (function
        | RequiresChecks(_, names) -> names
        | _ -> [])

let private stableVersionGaps branch =
    if not (branch.tags |> List.exists stableTag.IsMatch) then
        []
    else
        let requiresPullRequest =
            branch.rules
            |> List.exists (function
                | RequiresPullRequest _ -> true
                | _ -> false)

        let upToDate =
            branch.rules
            |> List.exists (function
                | RequiresChecks(upToDate, _) -> upToDate
                | _ -> false)

        [ if not requiresPullRequest then
              NoPullRequestRequired
          if List.isEmpty (checkNames branch) then NoCheckRequired
          elif not upToDate then ChecksMayBeOutdated ]

let private branchGaps branch =
    [ yield! protectionGaps branch
      yield! branch.bypassable |> List.map Bypassable
      yield! approvalGaps branch
      yield! stableVersionGaps branch
      yield! checkNames branch |> List.filter version.IsMatch |> List.map VersionInCheckName ]

let private publicSecurityGaps security =
    [ if not security.privateReporting then
          NoPrivateReporting
      if not security.secretScanning then
          NoSecretScanning
      if not security.pushProtection then
          NoPushProtection ]

let gaps (repo: Repo) =
    [ if not repo.deletesMergedBranches then
          KeepsMergedBranches
      yield! descriptionGaps repo.description
      if not repo.securityUpdates then
          NoSecurityUpdates
      match repo.visibility with
      | Public(security, branch) ->
          yield! publicSecurityGaps security
          yield! branch |> Option.map branchGaps |> Option.defaultValue []
      | Private -> () ]
