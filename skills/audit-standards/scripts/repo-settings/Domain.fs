/// The settings rules of the standard, independent of how gh spells them.
module Domain

type Rule =
    | BlocksDeletion
    | BlocksForcePush
    | RequiresPullRequest
    | RequiresChecks of upToDate: bool * names: string list
    | OtherRule

type DefaultBranch =
    { rules: Rule list
      /// Rulesets of any kind, also disabled ones and ones for other branches.
      rulesetCount: int
      /// The rulesets behind `rules` that somebody may bypass.
      bypassable: string list
      tags: string list }

type Branch =
    /// GitHub offers rulesets on a private repository only on a paid plan.
    | Private
    | NoCommits
    | Public of DefaultBranch

type Repo =
    { name: string
      deletesMergedBranches: bool
      branch: Branch }

type Gap =
    | KeepsMergedBranches
    | Unprotected
    /// Rulesets exist but leave these unblocked.
    | PartlyProtected of missing: Rule list
    | Bypassable of ruleset: string
    | NoPullRequestRequired
    | NoCheckRequired
    | ChecksMayBeOutdated
    | VersionInCheckName of check: string

type Fix =
    | DeleteMergedBranches
    | AddRuleset

/// Only what has one right answer in every repository. A required check needs
/// the name of that repository's job, and a wrong one blocks every merge; an
/// existing ruleset may be the way it is on purpose.
let fixFor gap =
    match gap with
    | KeepsMergedBranches -> Some DeleteMergedBranches
    | Unprotected -> Some AddRuleset
    | PartlyProtected _
    | Bypassable _
    | NoPullRequestRequired
    | NoCheckRequired
    | ChecksMayBeOutdated
    | VersionInCheckName _ -> None
