/// What a repo's open Dependabot alerts say, read as the digest's values.
///
/// Pure, so it has a suite: the severity counts feed the ALERTS column, and
/// the high and critical ones become an ATTENTION row naming their packages.
module Alerts

open System.Text.RegularExpressions
open Domain

let private day (timestamp: string) = timestamp.Substring(0, 10)

/// Severities rather than a bare count: one critical outranks a pile of lows.
let counts (alerts: Wire.Alert list) =
    match alerts with
    | [] -> Clean
    | alerts ->
        alerts
        |> List.countBy (fun alert -> Severity.parse alert.securityAdvisory.severity)
        |> List.sortBy (fun (severity, _) -> Severity.rank severity, Severity.name severity)
        |> Counts

/// A PR bumps a package when one of its title's words is the package, so
/// `vite` does not match a bump of `vitest`, and Dependabot's "A, B and C"
/// needs the trimmed commas. A grouped bump ("Bump the npm group … with 8
/// updates") names none in its title, so its body is read too — but only
/// Dependabot's own "Updates `pkg` from" line per package, since the release
/// notes quoted below it name packages the PR does not touch.
let private bumps (package: string) (pull: Wire.Pull) =
    pull.title.Split ' ' |> Array.exists (fun word -> word.TrimEnd ',' = package)
    || Regex.IsMatch(pull.body, $"^Updates `{Regex.Escape package}` from ", RegexOptions.Multiline)

/// One row per repo, and only for high or critical alerts: the rest stay a
/// count in the ALERTS column. `who` carries the worst severity, the title the
/// packages, the date the oldest such alert.
let attention (repo: string) (pulls: Wire.Pull list) (alerts: Wire.Alert list) =
    let severe =
        alerts
        |> List.filter (fun alert -> Severity.rank (Severity.parse alert.securityAdvisory.severity) <= Severity.rank High)

    match severe with
    | [] -> None
    | severe ->
        let packages = severe |> List.map (fun alert -> alert.dependency.package.name) |> List.distinct

        let worst =
            severe
            |> List.map (fun alert -> Severity.parse alert.securityAdvisory.severity)
            |> List.minBy Severity.rank

        let fixingPr =
            pulls
            |> List.tryFind (fun pull -> packages |> List.exists (fun package -> bumps package pull))
            |> Option.map (fun pull -> pull.number)

        Some
            { kind = SecurityAlert fixingPr
              target = repo
              who = Severity.name worst
              date = severe |> List.map (fun alert -> day alert.createdAt) |> List.min
              title = String.concat ", " packages }
