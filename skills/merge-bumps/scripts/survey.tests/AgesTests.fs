module AgesTests

open System
open Expecto
open Domain

let private now = DateTimeOffset(2027, 1, 1, 12, 0, 0, TimeSpan.Zero)

let private arrival (release: Release) =
    { package = "some_package"
      version = "1.0.0"
      release = release }

let private aged (age: TimeSpan) = arrival (ReleasedAt(now - age))

let private verdict arrivals = Ages.verdict now (Arrivals arrivals)

let private isUnknown =
    function
    | Unknown _ -> true
    | Young _
    | Ready _ -> false

let tests =
    testList
        "Ages"
        [ test "is ready from the moment the seventh day is over" {
              // Arrange
              let week = TimeSpan.FromDays 7.0

              // Act & Assert
              Expect.equal (verdict [ aged week ]) (Ready 7) "seven days to the second"
              Expect.equal (verdict [ aged (week - TimeSpan.FromSeconds 1.0) ]) (Young 6) "one second short"
          }

          test "lets the youngest version decide" {
              // Act
              let verdict = verdict [ aged (TimeSpan.FromDays 90.0); aged (TimeSpan.FromDays 2.0) ]

              // Assert
              Expect.equal verdict (Young 2) "one young version is enough"
          }

          test "one version without a date leaves the refresh undecided" {
              // Act
              let verdict = verdict [ aged (TimeSpan.FromDays 90.0); arrival (NoDate "no answer") ]

              // Assert
              Expect.isTrue (isUnknown verdict) "it may be the youngest"
          }

          test "nothing found and nothing readable are unknown, not ready" {
              // Act & Assert
              Expect.isTrue (isUnknown (verdict [])) "no arrival"
              Expect.isTrue (isUnknown (Ages.verdict now (Unread "pnpm-lock.yaml"))) "unread lockfile"
          } ]
