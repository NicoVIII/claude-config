/// The label sets are the ones standards' github.md allows and rules out.
module FoundationTests

open Expecto
open Domain

let tests =
    testList
        "Foundation"
        [ test "an issue without the foundation label is not counted" {
              // Act — a scope label alone is a Scope: label of another type
              let bucket = Foundation.classify [ "bug"; "security" ]

              // Assert
              Expect.isNone bucket "scopes belong to foundation issues only"
          }

          test "a foundation issue falls under its one scope" {
              // Act
              let bucket = Foundation.classify [ "foundation"; "code-quality" ]

              // Assert
              Expect.equal bucket (Some(Scoped CodeQuality)) "the label's scope"
          }

          test "a foundation issue with no scope label is unscoped" {
              // Act
              let bucket = Foundation.classify [ "foundation"; "help wanted" ]

              // Assert
              Expect.equal bucket (Some Unscoped) "rollout has not reached it"
          }

          test "two scope labels are flagged rather than counted twice" {
              // Act
              let bucket = Foundation.classify [ "testing"; "foundation"; "tooling" ]

              // Assert
              Expect.equal bucket (Some MultiScoped) "the standard allows exactly one"
          }

          test "the spread keeps every bucket and lists repos most issues first" {
              // Arrange
              let repos =
                  [ "me/b", [ Scoped Security; Unscoped ]
                    "me/a", [ Scoped Security ]
                    "me/c", [ Scoped Security; Scoped Security ] ]

              // Act
              let spread = Foundation.spread repos

              // Assert
              Expect.equal
                  spread
                  [ Scoped Tooling, []
                    Scoped Documentation, []
                    Scoped CodeQuality, []
                    Scoped Testing, []
                    Scoped Security, [ "me/c", 2; "me/a", 1; "me/b", 1 ]
                    Unscoped, [ "me/b", 1 ]
                    MultiScoped, [] ]
                  "ties broken by repo name"
          } ]
