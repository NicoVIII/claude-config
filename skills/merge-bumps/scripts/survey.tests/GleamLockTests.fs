module GleamLockTests

open Expecto
open GleamLock

let private line (name: string) (version: string) (source: string) =
    $"  {{ name = \"{name}\", version = \"{version}\", build_tools = [\"gleam\"], requirements = [], otp_app = \"{name}\", source = \"{source}\", outer_checksum = \"AB\" }},"

let private diffOf (path: string) (changed: string list) =
    [ $"diff --git a/{path} b/{path}"
      "index 8e5c0ca..e2fe352 100644"
      $"--- a/{path}"
      $"+++ b/{path}"
      "@@ -13,7 +13,7 @@ packages = ["
      " " + line "untouched" "1.0.0" "hex" ]
    @ changed
    |> String.concat "\n"

let private diff = diffOf "packages/one/manifest.toml"

let tests =
    testList
        "GleamLock"
        [ test "pairs the versions a package moved between" {
              // Arrange
              let changes =
                  changes (diff [ "-" + line "gleam_time" "1.12.0" "hex"; "+" + line "gleam_time" "1.13.0" "hex" ])

              // Act
              let bumps = bumps changes

              // Assert
              Expect.equal
                  (bumps |> List.map (fun bump -> bump.name, bump.fromVersion, bump.toVersion, bump.level))
                  [ "gleam_time", "1.12.0", "1.13.0", Domain.Minor ]
                  "one bump"

              Expect.isEmpty changes.unread "the file header is no content"
          }

          test "a package new to the lockfile arrives without being a bump" {
              // Act
              let changes = changes (diff [ "+" + line "splitter" "1.3.0" "hex" ])

              // Assert
              Expect.equal (arrivals changes |> List.map (fun package -> package.name)) [ "splitter" ] "arrives"
              Expect.isEmpty (bumps changes) "moved from nowhere"
          }

          test "names one arrival for a package two lockfiles share" {
              // Arrange
              let one path = diffOf path [ "+" + line "splitter" "1.3.0" "hex" ]

              // Act
              let changes = changes (one "a/manifest.toml" + "\n" + one "b/manifest.toml")

              // Assert
              Expect.hasLength (arrivals changes) 1 "the same version is dated once"
              Expect.equal (lockfilesMoving "splitter" changes) 2 "but both lockfiles moved"
          }

          test "pairs no versions across two lockfiles" {
              // Arrange — one lockfile drops the package, the other takes it in
              let dropped = diffOf "a/manifest.toml" [ "-" + line "splitter" "1.2.0" "hex" ]
              let taken = diffOf "b/manifest.toml" [ "+" + line "splitter" "1.3.0" "hex" ]

              // Act & Assert
              Expect.isEmpty (bumps (changes (dropped + "\n" + taken))) "neither moved"
          }

          test "ignores what other files change" {
              // Act
              let changes = changes (diffOf "packages/one/gleam.toml" [ "+" + line "splitter" "1.3.0" "hex" ])

              // Assert
              Expect.equal changes { removed = []; added = []; unread = [] } "not a lockfile"
          }

          test "keeps a changed line it cannot read" {
              // Arrange — a package line in a format Gleam does not write today
              let odd = "+  { version = \"1.3.0\", name = \"splitter\" },"

              // Act & Assert
              Expect.equal (changes (diff [ odd ])).unread [ odd ] "must not pass for nothing new"
          } ]
