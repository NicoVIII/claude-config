/// The tables are the ones Renovate wrote in NicoVIII/gleam-libs, except where a
/// case says otherwise.
module RenovateBodyTests

open Expecto
open Domain
open RenovateBody

let private body (table: string) =
    $"> [!IMPORTANT]\nA notice.\n<hr>\n\nThis PR contains the following updates:\n\n{table}\n\n---\n\n### Release Notes\n"

let private bumps (table: string) =
    match parse (body table) with
    | Updates bumps -> bumps
    | LockfileRefresh -> failtest "read as a lockfile refresh"

/// Renovate's own table shape, for the cases that are about versions only.
let private row (kind: string) (change: string) =
    bumps $"| Package | Update | Change |\n|---|---|---|\n| some/tool | {kind} | {change} |"

let private levelOf kind change = (row kind change |> List.exactlyOne).level

let private isUnclear =
    function
    | Unclear _ -> true
    | Patch
    | Minor
    | Major -> false

let tests =
    testList
        "RenovateBody"
        [ test "reads the package, its link and both versions" {
              // Act
              let found =
                  bumps
                      "| Package | Update | Change |\n|---|---|---|\n| [casey/just](https://redirect.github.com/casey/just) | minor | `1.59.0` → `1.60.0` |"

              // Assert
              Expect.equal
                  found
                  [ { name = "casey/just"
                      fromVersion = "1.59.0"
                      toVersion = "1.60.0"
                      level = Minor
                      home = Some "https://redirect.github.com/casey/just" } ]
                  "one bump"
          }

          test "finds the columns by their heading" {
              // Arrange — a Type column, and a second link in the package cell
              let table =
                  "| Package | Type | Update | Change |\n|---|---|---|---|\n| [erlang](https://hub.docker.com/_/erlang) ([source](https://redirect.github.com/erlang/docker-erlang-otp)) | image | major | `27.3.4.21` → `29.2.1` |"

              // Act
              let found = bumps table

              // Assert
              Expect.equal
                  (found |> List.map (fun bump -> bump.name, bump.toVersion, bump.level))
                  [ "erlang", "29.2.1", Major ]
                  "the Type column shifts nothing"
          }

          test "reads every row of a grouped PR, and no table of the release notes" {
              // Arrange — constructed: no grouped PR has been seen yet
              let table =
                  "| Package | Update | Change |\n|---|---|---|\n| a | minor | `1.0.0` → `1.1.0` |\n| b | patch | [`2.0.0` → `2.0.1`](https://example.test/diff) |\n\n| Package | Update | Change |\n|---|---|---|\n| c | major | `1.0.0` → `2.0.0` |"

              // Act & Assert
              Expect.equal (bumps table |> List.map (fun bump -> bump.name)) [ "a"; "b" ] "the first table only"
          }

          test "tells a lockfile refresh from updates" {
              // Act
              let found =
                  parse (body "| Update | Change |\n|---|---|\n| lockFileMaintenance | All locks refreshed |")

              // Assert
              Expect.equal found LockfileRefresh "no Package column, no versions"
          }

          test "takes the worse of Renovate's word and the versions" {
              // Arrange — to Renovate a step within 0.x is minor
              let cases =
                  [ "minor", "`0.27.2` → `0.28.0`", Major
                    "minor", "`^0.27.2` → `^0.28.0`", Major
                    "minor", "`read-versions/v0.1.0` → `read-versions/v0.2.0`", Major
                    "major", "`1.2.0` → `1.3.0`", Major
                    "patch", "`1.2.0` → `1.2.1`", Patch ]

              // Act & Assert
              for kind, change, expected in cases do
                  Expect.equal (levelOf kind change) expected change
          }

          test "goes by Renovate's word where a range does not compare" {
              // Arrange
              let cases =
                  [ "major", "`>= 6.0.0 and < 7.0.0` → `>= 6.0.0 and < 8.0.0`", Major
                    "minor", "`>= 1.0.0 and < 1.2.0` → `>= 1.0.0 and < 1.3.0`", Minor
                    "minor", "`>= 0.5.0 and < 0.6.0` → `>= 0.5.0 and < 0.7.0`", Major ]

              // Act & Assert
              for kind, change, expected in cases do
                  Expect.equal (levelOf kind change) expected change
          }

          test "an update without a level, or one it cannot read, is unclear" {
              // Arrange
              let cases =
                  [ "digest", "`d752cd1` → `c411af6`"
                    "digest", "`1234567` → `1234568`"
                    "pinDigest", " → `c411af6`" ]

              // Act & Assert
              for kind, change in cases do
                  Expect.isTrue (levelOf kind change |> isUnclear) $"{kind} {change}"
          }

          test "keeps an escaped pipe inside its cell" {
              // Act
              let found = row "major" @"`^1.0.0 \|\| ^2.0.0` → `^2.0.0 \|\| ^3.0.0`"

              // Assert
              Expect.equal (found |> List.map (fun bump -> bump.toVersion)) [ "^2.0.0 || ^3.0.0" ] "one cell"
          }

          test "tells a range from a version" {
              // Arrange
              let isRange version = row "minor" $"`1.0.0` → `{version}`" |> List.exactlyOne |> isRange

              // Act & Assert
              for range in [ "^1.2.0"; "~> 1.2"; ">= 1.0.0 and < 2.0.0"; "1.2.x"; "1.x"; "1.*" ] do
                  Expect.isTrue (isRange range) range

              for version in [ "1.2.0"; "v1.2"; "1.2.0-next.1"; "read-versions/v0.2.0" ] do
                  Expect.isFalse (isRange version) version
          }

          test "a body without the table names no bump" {
              // Act & Assert
              Expect.equal (parse "Something else entirely.") (Updates []) "nothing guessed"
          } ]
