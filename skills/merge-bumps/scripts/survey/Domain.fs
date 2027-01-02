/// What the survey is about, independent of how gh spells it.
///
/// Every value that reaches the reader as text is a case here, and Render.fs
/// holds the mapping back to strings — so the vocabulary SKILL.md classifies on
/// lives in one place, and adding a case breaks the render match until it is
/// handled.
module Domain

open System

/// Whose pull request it is. The two write their bodies differently, are asked
/// for a rebase differently, and mean different things by a lockfile-only diff.
type Bot =
    | Dependabot
    | Renovate

/// How far a bump moves. Pre-1.0 minors are Major because `0.27 -> 0.28` breaks
/// as freely as `1.0 -> 2.0` does.
type Level =
    | Patch
    | Minor
    | Major
    /// A version pair this cannot compare, an update without a level (a digest,
    /// a pin), or a PR whose body and title name no bump at all. Ranked with Major, so the
    /// parse regressing — as it did on nuget's phrasing (fd9763a) — flags PRs
    /// rather than waving them through as patches.
    | Unclear of why: string

module Level =
    /// Worst first: a grouped PR is as risky as its riskiest member.
    let rank =
        function
        | Unclear _ -> 0
        | Major -> 1
        | Minor -> 2
        | Patch -> 3

/// One dependency a PR moves, as its body, its title or its lockfile diff says.
type Bump =
    { name: string
      fromVersion: string
      toVersion: string
      level: Level
      /// The project link markdown-style bodies carry, as the fallback when the
      /// body holds no release-notes or changelog URL.
      home: string option }

/// GitHub's `mergeStateStatus`. Only Dirty and Behind decide anything on their
/// own — they are the needs-rebase signals — but the rest are echoed rather than
/// collapsed, because "why can't this merge" is the question the reader is asking.
type MergeState =
    | Clean
    | Dirty
    | Blocked
    | Behind
    | Unstable
    | Draft
    | OtherState of string

module MergeState =
    let parse =
        function
        | "CLEAN" -> Clean
        | "DIRTY" -> Dirty
        | "BLOCKED" -> Blocked
        | "BEHIND" -> Behind
        | "UNSTABLE" -> Unstable
        | "DRAFT" -> Draft
        | other -> OtherState other

/// A check with no conclusion yet is pending, not red; lib/gh's Conclusion
/// decides which is which.
type Ci =
    /// At least one check succeeded and none failed or is still running.
    | Green
    | Pending
    | Red of failing: (string * string option) list
    /// No check ran: the rollup is empty, or every check concluded NEUTRAL or
    /// SKIPPED. Not Green, which SKILL.md reads as evidence that CI ran (#11);
    /// not Pending, which skips the PR, so a repo whose workflows never run on
    /// these PRs would be skipped forever without saying why.
    | NoChecks

/// Which files the diff touches. A lockfile moves alone in an ordinary bump
/// whenever no manifest has to change: the range already allows the new version,
/// or the package is a dependency's own, as in most security fixes.
type Files =
    | Manifest
    | LockOnly of names: string list

type Release =
    | ReleasedAt of DateTimeOffset
    | NoDate of why: string

/// A version a lockfile refresh brings in.
type Arrival =
    { package: string
      version: string
      release: Release }

/// No bot waits before a lockfile refresh, so its versions have to be dated
/// here. Unread is a lockfile this cannot date, never one with nothing new.
type Refresh =
    | Arrivals of Arrival list
    | Unread of why: string

/// Days are whole days elapsed, so 6 days and 23 hours is 6.
type Age =
    | Young of days: int
    | Ready of days: int
    | Unknown of why: string

/// Where the lockfile went when a PR changed a version range. CI installs what
/// the lockfile says, so green CI covers the new version only if it moved.
type RangeLock =
    | LockedAt of versions: string list
    /// Several lockfiles changed and some kept the old version.
    | MovedInSome of moved: int * lockfiles: int
    | NotMoved
    | NotRead of lockfiles: string list

type Method =
    | Squash
    | Merge
    | Rebase

type Pr =
    { number: int
      bot: Bot
      /// The commit surveyed. A merge pinned to it refuses a diff nobody dated.
      head: string
      baseBranch: string
      title: string
      level: Level
      bumps: Bump list
      merge: MergeState
      ci: Ci
      files: Files
      /// The path of every file in the diff.
      changed: string list
      /// The bumps a lock-only Dependabot PR names but its diff does not hold.
      missing: Bump list
      refresh: Refresh option
      /// The bumps that changed a range, by dependency name.
      ranges: (string * RangeLock) list
      /// Another open Dependabot PR that makes this one redundant.
      supersededBy: int option
      notes: string list }
