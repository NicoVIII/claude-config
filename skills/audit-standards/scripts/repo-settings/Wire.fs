/// gh's wire shapes. Field names match the JSON keys verbatim.
module Wire

open System.Text.Json

/// `name` is empty in a repository without commits.
type BranchRef = { name: string }

type Repo =
    { nameWithOwner: string
      visibility: string
      isFork: bool
      isArchived: bool
      /// Empty where the repository has none.
      description: string
      defaultBranchRef: BranchRef option
      deleteBranchOnMerge: bool }

/// A rule as Facts' `--jq` flattens it. GitHub sends `parameters` only on the
/// rule types that have any, and the strict decode has no optional keys.
type Rule =
    { ``type``: string
      ruleset_id: int64
      strict: bool
      approvals: int
      contexts: string list }

type RulesetRef = { id: int64 }

/// GitHub leaves `bypass_actors` out for a reader without write access. The
/// strict decode then aborts, rather than reporting a ruleset nobody bypasses.
type Ruleset =
    { name: string
      bypass_actors: JsonElement list }

type Tag = { name: string }

/// `security_and_analysis` as Facts' `--jq` flattens it, one status per key.
type Security =
    { secret_scanning: string
      push_protection: string }

/// The answer of the endpoints that switch one feature on or off.
type Switch = { enabled: bool }
