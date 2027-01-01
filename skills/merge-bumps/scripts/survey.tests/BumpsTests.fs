/// Bumps earns a unit suite on the strategy's own terms: it is the only part of
/// survey with no gh call to fake around, both regressions the run log records
/// live here, and each case is a table row — pushing them through a process
/// would be slower and would report failures far less precisely.
module BumpsTests

open Expecto
open Domain

let private npmBody =
    """Updates `lodash` from 4.17.20 to 4.17.21
- [Release notes](https://github.com/lodash/lodash/releases)"""

let private nugetBody =
    """Updated [FSharp.Core](https://github.com/dotnet/fsharp) from 9.0.100 to 9.0.101"""

let private groupedBody =
    """Bumps the npm group with 2 updates:

Updates `jest` from 29.6.0 to 29.7.0
Updates `axios` from 0.27.2 to 1.0.0"""

let tests =
    testList
        "Bumps"
        [ test "reads both phrasings Dependabot writes dependency lines in" {
              // Arrange — nuget's bracket form is what the npm-only pattern
              // missed (fd9763a)
              let cases =
                  [ npmBody, "lodash", "4.17.20", "4.17.21"
                    nugetBody, "FSharp.Core", "9.0.100", "9.0.101" ]

              // Act & Assert
              for body, name, fromVersion, toVersion in cases do
                  let parsed = Bumps.parse body "irrelevant title"

                  Expect.equal
                      (parsed |> List.map (fun bump -> bump.name, bump.fromVersion, bump.toVersion))
                      [ name, fromVersion, toVersion ]
                      $"'{body}' should yield one dependency line"
          }

          test "keeps the project link off a markdown-style line" {
              // Act
              let parsed = Bumps.parse nugetBody "irrelevant title"

              // Assert — the only fallback when a body links no release notes
              Expect.equal (parsed |> List.map (fun bump -> bump.home)) [ Some "https://github.com/dotnet/fsharp" ] "home"
          }

          test "reads every member of a grouped PR, not just the title" {
              // Act
              let parsed = Bumps.parse groupedBody "Bump the npm group with 2 updates"

              // Assert
              Expect.equal (parsed |> List.map (fun bump -> bump.name)) [ "jest"; "axios" ] "both members"
          }

          test "falls back to the title when the body carries no dependency line" {
              // Arrange — a body that is release notes only
              let body = "## What's changed\nLots of things."

              // Act
              let parsed = Bumps.parse body "Bump lodash from 4.17.20 to 4.17.21"

              // Assert
              Expect.equal (parsed |> List.map (fun bump -> bump.name)) [ "lodash" ] "title fallback"
          }

          test "grades a bump by what can actually break" {
              // Arrange — the pre-1.0 minor is the row that matters: semver
              // lets 0.27 -> 0.28 break as freely as 1.0 -> 2.0
              let cases =
                  [ "4.17.20", "4.17.21", Patch
                    "29.6.0", "29.7.0", Minor
                    "0.27.2", "1.0.0", Major
                    "0.27.2", "0.28.0", Major
                    "0.27.2", "0.27.3", Patch
                    "1.2.3", "2.0.0", Major ]

              // Act & Assert
              for fromVersion, toVersion, expected in cases do
                  Expect.equal (Bumps.level fromVersion toVersion) expected $"{fromVersion} -> {toVersion}"
          }

          test "tolerates the version spellings that are not bare semver" {
              // Arrange
              let cases =
                  [ "v1.2.3", "v1.3.0", Minor
                    "6.0.0-preview.1", "6.0.0-preview.2", Patch
                    "5", "6", Major ]

              // Act & Assert
              for fromVersion, toVersion, expected in cases do
                  Expect.equal (Bumps.level fromVersion toVersion) expected $"{fromVersion} -> {toVersion}"
          }

          test "refuses to grade a version pair it cannot compare" {
              // Act
              let graded = Bumps.level "2024.1" "latest"

              // Assert — Unclear ranks with Major, so an exotic version gets
              // looked at rather than waved through as a patch
              Expect.isTrue
                  (match graded with
                   | Unclear _ -> true
                   | _ -> false)
                  "should be Unclear"
          }

          test "calls a PR nothing parsed out of Unclear rather than safe" {
              // Act
              let level = Bumps.worst []

              // Assert
              Expect.isTrue
                  (match level with
                   | Unclear _ -> true
                   | _ -> false)
                  "empty should be Unclear"
          }

          test "lets the riskiest member decide a grouped PR" {
              // Arrange
              let bumps = Bumps.parse groupedBody "irrelevant title"

              // Act & Assert — axios 0.27 -> 1.0 outranks jest's minor
              Expect.equal (Bumps.worst bumps) Major "worst member wins"
          }

          test "supersedes the PR whose target version is behind" {
              // Arrange — two open PRs on one dependency
              let older = Bumps.parse "Updates `axios` from 0.27.2 to 1.0.0" ""
              let newer = Bumps.parse "Updates `axios` from 0.27.2 to 1.1.0" ""

              // Act
              let behind = Bumps.supersededBy [ 131, newer ] older
              let ahead = Bumps.supersededBy [ 124, older ] newer

              // Assert
              Expect.equal behind (Some 131) "the lower target is superseded"
              Expect.equal ahead None "the survivor is not"
          }

          test "ranks no target that has no order" {
              // Arrange — a digest and a two-sided range against a version
              let toward (version: string) : Bump =
                  { name = "axios"
                    fromVersion = "1.0.0"
                    toVersion = version
                    level = Major
                    home = None }

              // Act & Assert
              for unordered in [ "c411af6"; ">= 1.0.0 and < 2.0.0" ] do
                  Expect.equal (Bumps.supersededBy [ 131, [ toward "1.1.0" ] ] [ toward unordered ]) None unordered
          }

          test "a major replaces another major, never a minor or a patch" {
              // Arrange — Dependabot keeps majors in PRs of their own, so both
              // are open at once and the smaller one is still wanted
              let toward (version: string) =
                  Bumps.parse $"Updates `axios` from 1.1.0 to {version}" ""

              // Act
              let supersedes theirs ours =
                  Bumps.supersededBy [ 131, toward theirs ] (toward ours) = Some 131

              // Assert
              Expect.isFalse (supersedes "2.0.0" "1.2.0") "major over minor"
              Expect.isFalse (supersedes "2.0.0" "1.1.1") "major over patch"
              Expect.isTrue (supersedes "3.0.0" "2.0.0") "major over major"
              Expect.isTrue (supersedes "1.2.0" "1.1.1") "minor over patch"
          }

          test "sorts 0.x the way Dependabot groups it" {
              // Arrange — to Dependabot 0.27 -> 0.28 is a minor
              let toward (version: string) =
                  Bumps.parse $"Updates `axios` from 0.27.2 to {version}" ""

              // Act & Assert
              Expect.equal (Bumps.supersededBy [ 131, toward "1.0.0" ] (toward "0.28.0")) None "1.0 is the major"
              Expect.equal (Bumps.supersededBy [ 131, toward "0.28.0" ] (toward "0.27.3")) (Some 131) "same group"
          }

          test "never replaces a bump from another version" {
              // Arrange — two projects of one repository on different versions
              let ours = Bumps.parse "Updates `axios` from 1.1.0 to 1.2.0" ""
              let theirs = Bumps.parse "Updates `axios` from 2.0.0 to 2.1.0" ""

              // Act & Assert
              Expect.equal (Bumps.supersededBy [ 131, theirs ] ours) None "the other project's bump"
          }

          test "a PR listing a package twice counts at its lowest" {
              // Arrange
              let ours = Bumps.parse "Updates `axios` from 1.1.0 to 1.2.0" ""

              let theirs =
                  Bumps.parse "Updates `axios` from 1.1.0 to 1.3.0\nUpdates `axios` from 1.1.0 to 1.1.1" ""

              // Act & Assert
              Expect.equal (Bumps.supersededBy [ 131, theirs ] ours) None "behind in one place"
          }

          test "replaces a grouped PR only when it covers every member" {
              // Arrange
              let group =
                  Bumps.parse "Updates `jest` from 29.6.0 to 29.7.0\nUpdates `axios` from 1.1.0 to 1.2.0" ""

              let axiosAlone = Bumps.parse "Updates `axios` from 1.1.0 to 1.3.0" ""

              let newerGroup =
                  Bumps.parse "Updates `jest` from 29.6.0 to 29.7.0\nUpdates `axios` from 1.1.0 to 1.3.0" ""

              // Act & Assert
              Expect.equal (Bumps.supersededBy [ 131, axiosAlone ] group) None "closing it would lose jest"
              Expect.equal (Bumps.supersededBy [ 131, newerGroup ] group) (Some 131) "nothing is lost"
          }

          test "leaves PRs on unrelated dependencies alone" {
              // Arrange
              let ours = Bumps.parse "Updates `lodash` from 4.17.20 to 4.17.21" ""
              let theirs = Bumps.parse "Updates `axios` from 0.27.2 to 1.0.0" ""

              // Act & Assert
              Expect.equal (Bumps.supersededBy [ 131, theirs ] ours) None "different dependency"
          }

          test "misses only the bumps a diff does not hold" {
              // Arrange — the old version, context and file names are no evidence
              let bumps =
                  Bumps.parse "Updates `minimatch` from 11.0.13 to 11.0.31\nUpdates `semver` from 7.8.6 to 7.8.7" ""

              let diff =
                  "+++ b/7.8.7/pnpm-lock.yaml\n-  minimatch@11.0.13:\n+  minimatch@11.0.31:\n   semver@7.8.7:"

              // Act
              let missing = Bumps.missingFrom diff bumps

              // Assert
              Expect.equal (missing |> List.map (fun bump -> bump.name)) [ "semver" ] "only semver is not added"
          }

          test "takes no longer version for the one it contains" {
              // Arrange
              let bumps = Bumps.parse "Updates `axios` from 1.2.0 to v1.2.1" ""
              let isMissing added = not (List.isEmpty (Bumps.missingFrom $"+{added}" bumps))

              // Act & Assert
              for other in [ "axios@11.2.1"; "axios@1.2.10"; "axios@1.2.1.4" ] do
                  Expect.isTrue (isMissing other) other

              for same in [ "axios@1.2.1:"; "axios v1.2.1 h1:x"; "\"1.2.1\""; "axios-1.2.1.tgz"; "axios (1.2.1-x86_64-linux)" ] do
                  Expect.isFalse (isMissing same) same
          }

          test "holds a fix that only drops the old copy" {
              // Arrange — npm removes a nested copy; the fixed one stands elsewhere
              let bumps = Bumps.parse "Updates `minimatch` from 3.0.4 to 3.1.2" ""
              let dropsOld = "-      \"version\": \"3.0.4\",\n-    },\n+    }"

              // Act & Assert
              Expect.isEmpty (Bumps.missingFrom dropsOld bumps) "the old copy is gone"
              Expect.isNonEmpty (Bumps.missingFrom (dropsOld + "\n+  \"version\": \"3.0.9\"") bumps) "moved elsewhere"
              Expect.isNonEmpty (Bumps.missingFrom "-  \"version\": \"2.0.0\"" bumps) "another package's copy"
          }

          test "does not look for a commit" {
              // Arrange — shortened in the body, written in full in the lockfile
              let bumps = Bumps.parse "Updates `foo` from `abc1234` to `def5678`" ""

              // Act & Assert
              Expect.isEmpty (Bumps.missingFrom "+source = \"git+https://x#def56789abcdef\"" bumps) "left to its level"
          }]
