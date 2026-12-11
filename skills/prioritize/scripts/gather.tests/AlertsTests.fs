/// The cases are the shapes seen on a real repo's alerts and Dependabot PRs.
module AlertsTests

open Expecto

let private alert (severity: string) (package: string) (created: string) : Wire.Alert =
    { securityAdvisory = { severity = severity }
      dependency = { package = { name = package } }
      createdAt = $"{created}T00:00:00Z" }

let private pullWith (number: int) (title: string) (body: string) : Wire.Pull =
    { number = number
      title = title
      body = body
      author = { login = "app/dependabot"; isBot = true }
      updatedAt = "2026-10-01T00:00:00Z"
      statusCheckRollup = None }

let private pull (number: int) (title: string) = pullWith number title ""

let tests =
    testList
        "Alerts"
        [ test "only medium and low alerts raise no row" {
              // Act
              let row = Alerts.attention "me/r" [] [ alert "medium" "postcss" "2026-08-11" ]

              // Assert
              Expect.isNone row "a count in the ALERTS column is enough"
          }

          test "a bump of vitest does not fix an alert on vite" {
              // Arrange — the real case: vitest's bump looked like the fix
              let alerts = [ alert "high" "vite" "2026-10-24"; alert "high" "nanoid" "2026-08-17" ]

              // Act
              let row = Alerts.attention "me/r" [ pull 54 "Bump vitest from 3.2.7 to 4.1.11 in /tests" ] alerts

              // Assert
              let row = Expect.wantSome row "high alerts raise a row"
              Expect.equal row.kind (Domain.SecurityAlert None) "no PR names vite or nanoid"
              Expect.equal row.title "vite, nanoid" "the packages, in alert order"
              Expect.equal row.date "2026-08-17" "the oldest severe alert"
          }

          test "a PR naming the package among several is the fix" {
              // Arrange
              let pulls =
                  [ pull 63 "Bump the npm group across 1 directory with 8 updates"
                    pull 64 "Bump nanoid, postcss and vite" ]

              // Act
              let row = Alerts.attention "me/r" pulls [ alert "critical" "vite" "2026-10-24"; alert "high" "x" "2026-10-01" ]

              // Assert
              let row = Expect.wantSome row "a critical alert raises a row"
              Expect.equal row.kind (Domain.SecurityAlert(Some 64)) "the grouped bump names no package"
              Expect.equal row.who "critical" "the worst severity"
          }

          test "a grouped bump fixes the package its body says it updates" {
              // Arrange — Dependabot's grouped title names no package; the
              // body has one "Updates" line per package, then release notes
              let body =
                  "Bumps the npm group with 2 updates: [vite](x) and [esbuild](y).\n\nUpdates `vite` from 7.3.2 to 8.0.16\n<details>nanoid is mentioned here</details>"

              let pulls = [ pullWith 29 "Bump the npm group across 1 directory with 2 updates" body ]

              // Act
              let vite = Alerts.attention "me/r" pulls [ alert "high" "vite" "2026-10-24" ]
              let nanoid = Alerts.attention "me/r" pulls [ alert "high" "nanoid" "2026-10-24" ]

              // Assert
              Expect.equal (Expect.wantSome vite "a row").kind (Domain.SecurityAlert(Some 29)) "its Updates line names vite"
              Expect.equal (Expect.wantSome nanoid "a row").kind (Domain.SecurityAlert None) "release notes do not count"
          }

          test "counts sort worst first" {
              // Act
              let counts = Alerts.counts [ alert "low" "a" "2026-01-01"; alert "high" "b" "2026-01-01"; alert "high" "c" "2026-01-01" ]

              // Assert
              Expect.equal counts (Domain.Counts [ Domain.High, 2; Domain.Low, 1 ]) "high before low"
          } ]
