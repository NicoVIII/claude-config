/// Reading what a Renovate PR updates out of the table in its body.
///
/// Columns are found by their heading, because Renovate leaves out the ones a
/// PR has no use for: `Type` is there for some managers only, and a lockfile
/// refresh has no `Package`.
module RenovateBody

open System
open System.Text.RegularExpressions
open Domain

type Update =
    | LockfileRefresh
    | Updates of Bump list

/// The release notes further down can hold tables of their own.
let private marker = "This PR contains the following updates:"

/// A `||` inside a range is written `\|\|`.
let private cells (row: string) =
    Regex.Split(row.Trim().Trim '|', @"(?<!\\)\|")
    |> Array.toList
    |> List.map (fun cell -> cell.Trim().Replace(@"\|", "|"))

let private table (body: string) =
    match body.IndexOf marker with
    | -1 -> []
    | start ->
        body.Substring(start + marker.Length).Split '\n'
        |> Array.toList
        |> List.map (fun line -> line.Trim())
        |> List.skipWhile (fun line -> line = "")
        |> List.takeWhile (fun line -> line.StartsWith '|')
        |> List.map cells

let private packagePattern = Regex(@"^\[(?<name>[^\]]+)\]\((?<home>[^)]*)\)")

let private package (cell: string) =
    let hit = packagePattern.Match cell

    if hit.Success then
        hit.Groups["name"].Value, Some hit.Groups["home"].Value
    else
        cell, None

let private changePattern = Regex(@"`(?<from>[^`]+)`\s*→\s*`(?<to>[^`]+)`")

/// A two-sided range does not compare, and Renovate calls a step from 0.5 to
/// 0.6 minor. The text mentioning a 0.x version is what is left to go by.
let private preOnePattern = Regex(@"(?<![\d.])0\.\d")

/// Renovate's own word for the update, for versions that do not compare.
let private named (kind: string) (toVersion: string) =
    match kind with
    | "major" -> Major
    | "minor" when preOnePattern.IsMatch toVersion -> Major
    | "minor" -> Minor
    | "patch" -> Patch
    | other -> Unclear $"{other} update"

/// Renovate's word and the versions both count, the worse one wins: the versions
/// know that a pre-1.0 minor breaks, the word knows a digest from a version.
let private level (kind: string) (fromVersion: string) (toVersion: string) =
    match Bumps.level fromVersion toVersion with
    | Unclear _ -> named kind toVersion
    | compared -> [ compared; named kind toVersion ] |> List.minBy Level.rank

let private bump (heading: string list) (row: string list) =
    let cell name =
        List.tryFindIndex ((=) name) heading
        |> Option.bind (fun index -> List.tryItem index row)
        |> Option.defaultValue ""

    let name, home = package (cell "Package")
    let changeCell = cell "Change"
    let change = changePattern.Match changeCell
    let fromVersion = change.Groups["from"].Value
    let toVersion = change.Groups["to"].Value

    { name = name
      fromVersion = if change.Success then fromVersion else "?"
      toVersion = if change.Success then toVersion else "?"
      level =
        if change.Success then
            level (cell "Update") fromVersion toVersion
        else
            Unclear $"cannot read the change {changeCell}"
      home = home }

/// A body without the table yields no bumps, which Bumps.worst reads as Unclear.
let parse (body: string) =
    match table body with
    | _ :: _ :: rows when rows |> List.exists (List.contains "lockFileMaintenance") -> LockfileRefresh
    | heading :: _ :: rows -> Updates(rows |> List.map (bump heading) |> List.distinct)
    | _ -> Updates []

/// An operator, a second bound, or an `x` in place of a number.
let private rangePattern = Regex(@"[\^~<>*| ]|\.[xX](\.|$)")

/// Whether a bump moved a range rather than a version.
let isRange (bump: Bump) = rangePattern.IsMatch bump.toVersion
