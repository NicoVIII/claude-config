/// The settings rules of the standard, independent of how gh spells them.
module Domain

type Rule =
    | BlocksDeletion
    | BlocksForcePush
    | RequiresPullRequest of approvals: int
    | RequiresChecks of upToDate: bool * names: string list
    | OtherRule

type DefaultBranch =
    { rules: Rule list
      /// Rulesets of any kind, also disabled ones and ones for other branches.
      rulesetCount: int
      /// The rulesets behind `rules` that somebody may bypass.
      bypassable: string list
      tags: string list }

/// The settings GitHub offers only on a public repository, or on a paid plan.
type PublicSecurity =
    { privateReporting: bool
      secretScanning: bool
      pushProtection: bool }

type Visibility =
    /// GitHub offers rulesets on a private repository only on a paid plan.
    | Private
    /// `None` in a repository without commits.
    | Public of PublicSecurity * DefaultBranch option

type Repo =
    { name: string
      /// Empty where the repository has none.
      description: string
      deletesMergedBranches: bool
      /// GitHub turns security updates off with the alerts they need, so this
      /// being on means both are.
      securityUpdates: bool
      visibility: Visibility }

type Gap =
    | KeepsMergedBranches
    | NoDescription
    /// The description opens with this filler instead of saying what the
    /// repository is.
    | FillerDescription of opener: string
    | Unprotected
    /// Rulesets exist but leave these unblocked.
    | PartlyProtected of missing: Rule list
    | Bypassable of ruleset: string
    | ApprovalsRequired of count: int
    | NoPullRequestRequired
    | NoCheckRequired
    | ChecksMayBeOutdated
    | VersionInCheckName of check: string
    | NoSecurityUpdates
    | NoPrivateReporting
    | NoSecretScanning
    | NoPushProtection

/// Push protection needs secret scanning, so EnableSecretScanning is applied
/// first: fixes run in the order Judge lists the gaps.
type Fix =
    | DeleteMergedBranches
    | AddRuleset
    | EnableSecurityUpdates
    | EnablePrivateReporting
    | EnableSecretScanning
    | EnablePushProtection

/// Only what has one right answer in every repository. A required check needs
/// the name of that repository's job, and a wrong one blocks every merge; an
/// existing ruleset may be the way it is on purpose; a description has to be
/// written.
let fixFor gap =
    match gap with
    | KeepsMergedBranches -> Some DeleteMergedBranches
    | Unprotected -> Some AddRuleset
    | NoSecurityUpdates -> Some EnableSecurityUpdates
    | NoPrivateReporting -> Some EnablePrivateReporting
    | NoSecretScanning -> Some EnableSecretScanning
    | NoPushProtection -> Some EnablePushProtection
    | NoDescription
    | FillerDescription _
    | PartlyProtected _
    | Bypassable _
    | ApprovalsRequired _
    | NoPullRequestRequired
    | NoCheckRequired
    | ChecksMayBeOutdated
    | VersionInCheckName _ -> None
