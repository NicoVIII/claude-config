/// Integration: every test here drives the real binary against a throwaway
/// config root. These cover the seams — dispatch, file creation, the abort
/// paths, the counting the README quotes — which is where this tool's bugs have
/// actually been. Where a test names a commit, that commit is the regression it
/// pins.
module CliTests

open System
open Expecto
open Harness

let private today = DateTime.Now.ToString "yyyy-MM-dd"

let private logTests =
    testList
        "log"
        [ test "opens the history with its pinned heading and the origin baseline" {
              withRoot (fun root ->
                  // Arrange — a skill that has just been written (45ad1bb)
                  root |> skill "demo" (words 42)

                  // Act
                  let result = root |> skillRefiner [ "demo"; "log"; "creation" ]

                  // Assert
                  Expect.equal result.ExitCode 0 $"should succeed, said: {result.Stderr}"
                  let log = root |> historyFile "demo" |> Option.defaultValue ""

                  Expect.stringStarts
                      log
                      "# Skill History\n\n"
                      "the heading is pinned so a created log matches a hand-written one"

                  Expect.stringContains
                      log
                      $"{today} · {sessionRepoName} · 42 words · created"
                      "and the first line is the size the log begins at")
          }

          test "re-seeds a creation-only log, so a baseline set before the text settled can be corrected" {
              withRoot (fun root ->
                  // Arrange — seeded early, then the draft is trimmed
                  root |> skill "demo" (words 42)
                  root |> skillRefiner [ "demo"; "log"; "creation" ] |> ignore
                  root |> skill "demo" (words 30)

                  // Act
                  let result = root |> skillRefiner [ "demo"; "log"; "creation" ]

                  // Assert
                  Expect.equal result.ExitCode 0 $"should succeed, said: {result.Stderr}"

                  Expect.equal
                      (root |> historyFile "demo")
                      (Some $"# Skill History\n\n{today} · {sessionRepoName} · 30 words · created\n")
                      "and the origin baseline is the trimmed size, logged once")
          }

          test "refuses a creation once a change has been logged against the baseline" {
              withRoot (fun root ->
                  // Arrange — a retro has now read that baseline, so it is load-bearing
                  root |> skill "demo" (words 42)
                  root |> skillRefiner [ "demo"; "log"; "creation" ] |> ignore
                  root |> skillRefiner [ "demo"; "log"; "retro"; "clean" ] |> ignore
                  let before = root |> historyFile "demo"

                  // Act
                  let result = root |> skillRefiner [ "demo"; "log"; "creation" ]

                  // Assert
                  Expect.equal result.ExitCode 1 "the late creation should be refused"
                  Expect.stringContains result.Stderr "already has changes logged" "the message says why"
                  Expect.equal (root |> historyFile "demo") before "and the log is untouched")
          }

          test "records the repo the session ran in, not the skill's directory" {
              withRoot (fun root ->
                  // Arrange
                  root |> skill "demo" "some prose"

                  // Act
                  let result = root |> skillRefiner [ "demo"; "log"; "retro"; "clean" ]

                  // Assert
                  Expect.equal result.ExitCode 0 $"should succeed, said: {result.Stderr}"

                  Expect.stringContains
                      (root |> historyFile "demo" |> Option.defaultValue "")
                      $"{today} · {sessionRepoName} · 2 words · retro clean"
                      "the entry carries today's date, the session repo and the file's size")
          }

          test "appends without disturbing the entries already there" {
              withRoot (fun root ->
                  // Arrange
                  root |> skill "demo" "some prose"
                  root |> logged "demo" [ "retro major: something went wrong" ]

                  // Act
                  let result = root |> skillRefiner [ "demo"; "log"; "fix"; "big"; "replaced the ladder" ]

                  // Assert
                  Expect.equal result.ExitCode 0 $"should succeed, said: {result.Stderr}"
                  let log = root |> historyFile "demo" |> Option.defaultValue ""
                  Expect.stringContains log "retro major: something went wrong" "the existing entry survives"
                  Expect.stringContains log "· 2 words · fix big: replaced the ladder" "the new entry is appended")
          }

          test "writes the retro and the fix of one pass as two entries" {
              withRoot (fun root ->
                  // Arrange — the pairing is what makes an unfixed finding
                  // visible: a clause with no fix beside it is the deferral
                  root |> skill "demo" (words 10)

                  // Act — the retro is logged against the size the run ran at,
                  // the fix against the size the edit left behind
                  root
                  |> skillRefiner [ "demo"; "log"; "retro"; "minor"; "footer placement guessed" ]
                  |> ignore

                  root |> skill "demo" (words 14)

                  let result =
                      root |> skillRefiner [ "demo"; "log"; "fix"; "small"; "footer placement pinned" ]

                  // Assert
                  Expect.equal result.ExitCode 0 $"should succeed, said: {result.Stderr}"
                  let log = root |> historyFile "demo" |> Option.defaultValue ""
                  Expect.stringContains log "· 10 words · retro minor: footer placement guessed" "the run's own size"
                  Expect.stringContains log "· 14 words · fix small: footer placement pinned" "and the edit's")
          }

          test "measures the SKILL.md itself rather than trusting a number it was handed" {
              withRoot (fun root ->
                  // Arrange — the caller is an agent that has just edited the
                  // file, so a count it retypes is a count that can be stale.
                  // The baseline every later ratio is read against is the last
                  // number that should arrive that way.
                  root |> skill "demo" (words 37)

                  // Act
                  let result = root |> skillRefiner [ "demo"; "log"; "compacted"; "cut the ladder" ]

                  // Assert
                  Expect.equal result.ExitCode 0 $"should succeed, said: {result.Stderr}"

                  Expect.stringContains
                      (root |> historyFile "demo" |> Option.defaultValue "")
                      "· 37 words · compacted: cut the ladder"
                      "the size is recorded when it is observed, not retyped")
          }

          test "reports accretion off the back of the fix, and only the fix" {
              withRoot (fun root ->
                  // Arrange — a fix is logged after the edit landed, so it is the
                  // one event that can report what the edit did to the size. The
                  // retro is logged before any edit, so a report there would be a
                  // projection.
                  root |> skill "demo" (words 120)
                  root |> loggedSized "demo" [ 100, "created" ]

                  // Act
                  let fix = root |> skillRefiner [ "demo"; "log"; "fix"; "small"; "trimmed the ladder" ]
                  let retro = root |> skillRefiner [ "demo"; "log"; "retro"; "clean" ]

                  // Assert
                  Expect.equal fix.ExitCode 0 $"should succeed, said: {fix.Stderr}"

                  Expect.stringContains
                      fix.Stdout
                      "1.20x its baseline of 100"
                      "the fix carries the accretion report, so nobody runs ratio separately"

                  Expect.isFalse
                      (fix.Stdout.Contains "growth trace:")
                      "the trace is ratio's, for /skill-compact; the fix reports only the headline"

                  Expect.isFalse (retro.Stdout.Contains "trigger") "the retro reports no ratio")
          }

          test "refuses to log a run for a skill with no SKILL.md to measure" {
              withRoot (fun root ->
                  // Arrange
                  root |> bareSkill "demo"

                  // Act
                  let result = root |> skillRefiner [ "demo"; "log"; "retro"; "clean" ]

                  // Assert
                  Expect.equal result.ExitCode 1 "should fail cleanly rather than record an unmeasured run"
                  Expect.stringContains result.Stderr "no SKILL.md" "the message says what is missing")
          }

          test "rejects a grade the vocabulary does not have, and names the ones it does" {
              withRoot (fun root ->
                  // Arrange — `friction` was the run log's word for it, and a
                  // stale caller must be told so rather than silently logged
                  root |> skill "demo" "some prose"

                  // Act
                  let result = root |> skillRefiner [ "demo"; "log"; "retro"; "friction"; "a clause" ]

                  // Assert
                  Expect.equal result.ExitCode 1 "an unknown grade is refused"
                  Expect.stringContains result.Stderr "usage:" "the message spells out the accepted forms"
                  Expect.stringContains result.Stderr "minor" "naming the grades that exist"
                  Expect.isNone (root |> historyFile "demo") "and nothing is written")
          }

          test "rejects an empty clause and leaves the log untouched" {
              withRoot (fun root ->
                  // Arrange — an entry saying nothing is one a later retro
                  // cannot match a recurrence against
                  root |> skill "demo" "some prose"

                  // Act
                  let result = root |> skillRefiner [ "demo"; "log"; "retro"; "minor"; "   " ]

                  // Assert
                  Expect.equal result.ExitCode 1 "a blank clause is refused"
                  Expect.stringContains result.Stderr "clause is empty" "the message names the problem"
                  Expect.isNone (root |> historyFile "demo") "and nothing is written")
          }

          test "rejects an unknown skill before anything else" {
              withRoot (fun root ->
                  // Arrange — no skill created

                  // Act
                  let result = root |> skillRefiner [ "ghost"; "log"; "retro"; "clean" ]

                  // Assert
                  Expect.equal result.ExitCode 1 "should fail"
                  Expect.stringContains result.Stderr "no skill named 'ghost'" "the message names the skill")
          } ]

let private maturityTests =
    testList
        "maturity"
        [ test "counts neither a creation, an edit nor a compaction as a run" {
              withRoot (fun root ->
                  // Arrange — all three share the log without being runs.
                  // Counting one as a run is the bug a8531b1 had to patch out of
                  // the shell version.
                  root |> skill "demo" (words 100)

                  root
                  |> logged "demo" [ "created"; "fix big: replaced the ladder"; "compacted: cut it back" ]

                  // Act
                  let result = root |> skillRefiner [ "demo"; "maturity" ]

                  // Assert
                  Expect.equal result.ExitCode 0 $"should succeed, said: {result.Stderr}"
                  Expect.stringContains result.Stdout "log holds no runs" "none of the three is one"
                  Expect.stringContains result.Stdout "0 runs" "and the count agrees"

                  Expect.stringContains
                      result.Stdout
                      "🧪 Experimental needs one run logged"
                      "the bar to clear is still named")
          }

          test "counts only the runs since the last major retro" {
              withRoot (fun root ->
                  // Arrange — a major retro in the middle ends the streak
                  root |> skill "demo" (words 100)

                  root
                  |> logged "demo" [ "retro clean"; "retro major: broke"; "retro minor: tweak"; "retro clean" ]

                  // Act
                  let result = root |> skillRefiner [ "demo"; "maturity" ]

                  // Assert
                  Expect.stringContains result.Stdout "4 runs" "every run counts toward the total"
                  Expect.stringContains result.Stdout "2 since the last major retro" "the streak restarts at the major"
                  Expect.stringContains result.Stdout "2 reviewed since the last big fix" "and so does the stable count")
          }

          test "a big fix leaves the Usable streak standing and ends the stable one" {
              withRoot (fun root ->
                  // Arrange — the edit replaced a mechanism, so the runs before
                  // it no longer vouch for the text; they still vouch for the
                  // outcomes, which is all 🟢 Usable claims. Wiring fix size
                  // to that streak kept every skill below Usable.
                  root |> skill "demo" (words 100)

                  root
                  |> logged "demo" [ "retro clean"; "retro clean"; "fix big: replaced the ladder"; "retro clean" ]

                  // Act
                  let result = root |> skillRefiner [ "demo"; "maturity" ]

                  // Assert
                  Expect.stringContains result.Stdout "3 runs" "the runs themselves are still on record"
                  Expect.stringContains result.Stdout "3 since the last major retro" "and all three still count toward Usable"
                  Expect.stringContains result.Stdout "1 reviewed since the last big fix" "only the top rung starts over at the fix")
          }

          test "a small fix is transparent to both streaks" {
              withRoot (fun root ->
                  // Arrange — wording moved, the procedure did not, so the run
                  // before the fix exercised the same mechanism as the run
                  // after it. This is what the small/big judgement is for.
                  root |> skill "demo" (words 100)

                  root
                  |> logged "demo" [ "retro clean"; "fix small: stale path corrected"; "retro minor: tweak" ]

                  // Act
                  let result = root |> skillRefiner [ "demo"; "maturity" ]

                  // Assert
                  Expect.stringContains result.Stdout "2 since the last major retro" "the small fix is transparent to this streak"
                  Expect.stringContains result.Stdout "2 reviewed since the last big fix" "and to the one above it")
          }

          test "logs a run nobody reviewed as a bare event" {
              withRoot (fun root ->
                  // Arrange
                  root |> skill "demo" (words 37)

                  // Act
                  let result = root |> skillRefiner [ "demo"; "log"; "run" ]

                  // Assert
                  Expect.equal result.ExitCode 0 $"should succeed, said: {result.Stderr}"

                  Expect.stringContains
                      (root |> historyFile "demo" |> Option.defaultValue "")
                      $"· {sessionRepoName} · 37 words · run\n"
                      "an unreviewed run has nothing to say beyond having happened")
          }

          test "refuses a clause on an unreviewed run" {
              withRoot (fun root ->
                  // Arrange — a clause is what a review finds, so a run that
                  // has one to give belongs in a retro
                  root |> skill "demo" (words 37)

                  // Act
                  let result = root |> skillRefiner [ "demo"; "log"; "run"; "went fine" ]

                  // Assert
                  Expect.equal result.ExitCode 1 "should be a usage error"
                  Expect.equal (root |> historyFile "demo") None "and nothing is written")
          }

          test "counts unreviewed runs toward Usable" {
              withRoot (fun root ->
                  // Arrange
                  root |> skill "demo" (words 100)
                  root |> logged "demo" [ "run"; "retro minor: tweak"; "run" ]

                  // Act
                  let result = root |> skillRefiner [ "demo"; "maturity" ]

                  // Assert
                  Expect.stringContains result.Stdout "🟢 Usable" "three runs without a major clear the bar, reviewed or not"
                  Expect.stringContains result.Stdout "1 reviewed since the last big fix" "only the retro is a reviewed run")
          }

          test "keeps unreviewed runs out of the Battle-tested count" {
              withRoot (fun root ->
                  // Arrange — six runs across two repos, but only four of them
                  // reviewed: nobody looked at whether the text held for the rest
                  root |> skill "demo" (words 100)

                  root
                  |> loggedIn
                      "demo"
                      [ "repo-a", "retro clean"
                        "repo-a", "retro minor: tweak"
                        "repo-a", "run"
                        "repo-b", "retro clean"
                        "repo-b", "run"
                        "repo-b", "retro minor: tweak" ]

                  // Act
                  let result = root |> skillRefiner [ "demo"; "maturity" ]

                  // Assert
                  Expect.stringContains result.Stdout "log supports 🟢 Usable" "four reviewed runs fall short of the top rung"
                  Expect.stringContains result.Stdout "6 runs; 6 since the last major retro" "all six still count as runs"
                  Expect.stringContains result.Stdout "4 reviewed since the last big fix" "and only the retros as reviewed")
          }

          test "reaches Usable at three clean-or-minor runs since the last reset" {
              withRoot (fun root ->
                  // Arrange — a minor does not break the streak
                  root |> skill "demo" (words 100)

                  root
                  |> logged "demo" [ "retro major: broke"; "retro clean"; "retro minor: tweak"; "retro clean" ]

                  // Act
                  let result = root |> skillRefiner [ "demo"; "maturity" ]

                  // Assert
                  Expect.stringContains result.Stdout "🟢 Usable" "three since the major clears the bar")
          }

          test "reaches Battle-tested on five good runs against unmoved text across repos" {
              withRoot (fun root ->
                  // Arrange — five clean-or-minor runs spread over two repos,
                  // with a wording fix in between: minors and small fixes are
                  // the normal texture of a good run, and demanding strictly
                  // clean runs against untouched text was a bar no skill ever
                  // cleared
                  root |> skill "demo" (words 100)

                  root
                  |> loggedIn
                      "demo"
                      [ "repo-a", "retro clean"
                        "repo-a", "retro minor: tweak"
                        "repo-a", "fix small: stale path corrected"
                        "repo-a", "retro minor: tweak"
                        "repo-b", "retro clean"
                        "repo-b", "retro minor: tweak" ]

                  // Act
                  let result = root |> skillRefiner [ "demo"; "maturity" ]

                  // Assert
                  Expect.stringContains result.Stdout "🛡️ Battle-tested" "five good runs across two repos is the top rung"
                  Expect.stringContains result.Stdout "across 2 repos" "the repo count comes from the stable runs")
          }

          test "drops the repo spread when no run has happened since the last big fix" {
              withRoot (fun root ->
                  // Arrange — three repos on record, but the trailing big fix
                  // leaves no stable run for the spread to describe
                  root |> skill "demo" (words 100)

                  root
                  |> loggedIn
                      "demo"
                      [ "repo-a", "retro clean"
                        "repo-b", "retro minor: tweak"
                        "repo-c", "fix big: replaced the ladder" ]

                  // Act
                  let result = root |> skillRefiner [ "demo"; "maturity" ]

                  // Assert
                  Expect.stringContains result.Stdout "0 reviewed since the last big fix" "the big fix ends the stable streak"

                  Expect.isFalse
                      (result.Stdout.Contains "repos)")
                      "a zero spread reads as a count of the whole log, so it goes unsaid")
          }

          test "reports the README's claim beside the rating the log supports" {
              withRoot (fun root ->
                  // Arrange — the README overclaims against runs that back a
                  // lower rung
                  root |> skill "demo" (words 100)
                  root |> listed "demo" "🟢 Usable"
                  root |> logged "demo" [ "retro major: aborted" ]

                  // Act
                  let result = root |> skillRefiner [ "demo"; "maturity" ]

                  // Assert — the log wins, but the disagreement is surfaced
                  Expect.stringContains result.Stdout "log supports 🧪 Experimental" "the log is the evidence"
                  Expect.stringContains result.Stdout "README says 🟢 Usable" "the claim is quoted back"

                  Expect.stringContains
                      result.Stdout
                      "update the README row to 🧪 Experimental"
                      "and the edit it implies is named, not left to be derived"

                  Expect.stringContains
                      result.Stdout
                      "restore the feedback footer"
                      "dropping back below 🟢 Usable puts the footer back")
          }

          test "names the footer edit when the log carries a skill up into Usable" {
              withRoot (fun root ->
                  // Arrange — three clean runs against a row nobody promoted yet
                  root |> skill "demo" (words 100)
                  root |> listed "demo" "🧪 Experimental"
                  root |> logged "demo" [ "retro clean"; "retro clean"; "retro clean" ]

                  // Act
                  let result = root |> skillRefiner [ "demo"; "maturity" ]

                  // Assert
                  Expect.stringContains result.Stdout "update the README row to 🟢 Usable" "the row moves up"

                  Expect.stringContains
                      result.Stdout
                      "remove the feedback footer"
                      "and a Usable skill is a daily driver where the footer is noise")
          }

          test "proposes no edit where the row already says what the log supports" {
              withRoot (fun root ->
                  // Arrange — one clean run, and a row that already agrees
                  root |> skill "demo" (words 100)
                  root |> listed "demo" "🧪 Experimental"
                  root |> logged "demo" [ "retro clean" ]

                  // Act
                  let result = root |> skillRefiner [ "demo"; "maturity" ]

                  // Assert
                  Expect.isFalse (result.Stdout.Contains "update the README row") "there is nothing to change")
          }

          test "does not read a claim as contradicted by a log with no runs" {
              withRoot (fun root ->
                  // Arrange — the shape e976e0c left behind: a row nobody
                  // demoted, above a log whose run evidence was discarded. The
                  // rung is absent from the output on purpose — printing it here
                  // is what made every retro re-propose the same demotion.
                  root |> skill "demo" (words 100)
                  root |> listed "demo" "🧪 Experimental"
                  root |> logged "demo" [ "created" ]

                  // Act
                  let result = root |> skillRefiner [ "demo"; "maturity" ]

                  // Assert
                  Expect.stringContains result.Stdout "README says 🧪 Experimental" "the claim is still quoted back"
                  Expect.stringContains result.Stdout "leave the row alone" "with no runs it is unbacked, not wrong"
                  Expect.isFalse (result.Stdout.Contains "log supports") "nothing is claimed against it")
          }

          test "says unlisted when the README has no row for the skill" {
              withRoot (fun root ->
                  // Arrange — skill exists, README table left empty
                  root |> skill "demo" (words 100)

                  // Act
                  let result = root |> skillRefiner [ "demo"; "maturity" ]

                  // Assert
                  Expect.stringContains result.Stdout "README says unlisted" "a missing row is not an error"

                  // A runless log withholds an edit against a row that exists,
                  // since it neither backs nor contradicts it. A missing row
                  // has nothing to protect, and 🚧 WIP asks for no evidence.
                  Expect.stringContains result.Stdout "add a README row at 🚧 WIP" "so the row is still asked for"
                  Expect.isFalse (result.Stdout.Contains "leave the row alone") "and not withheld as unbacked")
          }

          test "reads a row whose link text has no backticks" {
              withRoot (fun root ->
                  // Arrange
                  root |> skill "demo" (words 100)
                  root |> listedWithoutBackticks "demo" "🧪 Experimental"

                  // Act
                  let result = root |> skillRefiner [ "demo"; "maturity" ]

                  // Assert
                  Expect.stringContains result.Stdout "README says 🧪 Experimental" "the row is found"
                  Expect.isFalse (result.Stdout.Contains "add a README row") "and no duplicate is asked for")
          }

          test "aborts on a log line no reader can parse" {
              withRoot (fun root ->
                  // Arrange — a dated line with an unknown event. Skipping it
                  // would leave the counters quietly wrong.
                  root |> skill "demo" (words 100)
                  root |> logged "demo" [ "sideways" ]

                  // Act
                  let result = root |> skillRefiner [ "demo"; "maturity" ]

                  // Assert
                  Expect.equal result.ExitCode 1 "a log it cannot read is fatal, not skippable"
                  Expect.stringContains result.Stderr "event no reader knows" "the message names the line")
          } ]

let private ratioTests =
    testList
        "ratio"
        [ test "reports growth against the last compaction baseline" {
              withRoot (fun root ->
                  // Arrange — 100 words against a recorded baseline of 50
                  root |> skill "demo" (words 100)
                  root |> loggedSized "demo" [ 50, "compacted: cut it back" ]

                  // Act
                  let result = root |> skillRefiner [ "demo"; "ratio" ]

                  // Assert
                  Expect.equal result.ExitCode 0 $"should succeed, said: {result.Stderr}"
                  Expect.stringContains result.Stdout "100 words" "the current size"
                  Expect.stringContains result.Stdout "2.00x" "doubled since the baseline"
                  Expect.stringContains result.Stdout "last compaction" "and says where the baseline came from")
          }

          test "falls back to the creation baseline for a skill never compacted" {
              withRoot (fun root ->
                  // Arrange — the size its author settled on, which is what
                  // makes a first draft an anchor here where a first commit was
                  // not one
                  root |> skill "demo" (words 100)
                  root |> loggedSized "demo" [ 50, "created"; 80, "retro clean" ]

                  // Act
                  let result = root |> skillRefiner [ "demo"; "ratio" ]

                  // Assert
                  Expect.stringContains result.Stdout "2.00x its baseline of 50 (creation)" "creation is the anchor")
          }

          test "flags a skill over the growth trigger" {
              withRoot (fun root ->
                  // Arrange — 1.6x, just past the 1.5x trigger
                  root |> skill "demo" (words 80)
                  root |> loggedSized "demo" [ 50, "compacted: cut it back" ]

                  // Act
                  let result = root |> skillRefiner [ "demo"; "ratio" ]

                  // Assert
                  Expect.stringContains result.Stdout "over the 1.5x trigger" "1.6x is over"
                  Expect.stringContains result.Stdout "/skill-compact" "and names the pass that fixes it")
          }

          test "prints the growth trace with each move and the clause explaining it" {
              withRoot (fun root ->
                  // Arrange — the curve the headline compresses into one number
                  root |> skill "demo" (words 120)

                  root
                  |> loggedSized
                      "demo"
                      [ 100, "created"
                        120, "retro minor: footer placement guessed"
                        90, "compacted: merged the retraction rules" ]

                  // Act
                  let result = root |> skillRefiner [ "demo"; "ratio" ]

                  // Assert
                  Expect.stringContains result.Stdout "growth trace:" "the trace is labelled"
                  Expect.stringContains result.Stdout "created · 100 words" "the origin carries no delta"

                  Expect.stringContains
                      result.Stdout
                      "retro minor · 120 words (+20) — footer placement guessed"
                      "a rise is attributed to the entry whose clause explains it"

                  Expect.stringContains
                      result.Stdout
                      "compacted · 90 words (-30) — merged the retraction rules"
                      "and so is a fall")
          }

          test "reports the risen floor a headline against the last compaction hides" {
              withRoot (fun root ->
                  // Arrange — three cycles ending higher each time, so the
                  // headline reads a reassuring 1.20x while the file is 3x the
                  // smallest it was ever compacted to
                  root |> skill "demo" (words 120)

                  root
                  |> loggedSized
                      "demo"
                      [ 40, "compacted: first pass"
                        60, "retro major: something"
                        70, "compacted: second pass"
                        90, "retro major: something else"
                        100, "compacted: third pass" ]

                  // Act
                  let result = root |> skillRefiner [ "demo"; "ratio" ]

                  // Assert
                  Expect.equal result.ExitCode 0 $"should succeed, said: {result.Stderr}"
                  Expect.stringContains result.Stdout "1.20x its baseline of 100" "the headline is unchanged"
                  Expect.stringContains result.Stdout "3.00x its lowest baseline of 40" "and the floor is measured too"
                  Expect.stringContains result.Stdout "2026-01-01" "naming the cycle it dates from"
                  Expect.stringContains result.Stdout "risen 60 words over 2 cycles" "with the drift spelled out")
          }

          test "says nothing about the floor while the last deliberate size is the lowest" {
              withRoot (fun root ->
                  // Arrange — the second cycle landed below the first, so there
                  // is no ratchet and the extra line would be noise
                  root |> skill "demo" (words 120)

                  root
                  |> loggedSized "demo" [ 90, "compacted: first pass"; 80, "compacted: second pass" ]

                  // Act
                  let result = root |> skillRefiner [ "demo"; "ratio" ]

                  // Assert
                  Expect.equal result.ExitCode 0 $"should succeed, said: {result.Stderr}"
                  Expect.stringContains result.Stdout "1.50x its baseline of 80" "the headline still reports"
                  Expect.isFalse (result.Stdout.Contains "lowest baseline") "but the floor line stays silent")
          }

          test "stays quiet about growth when it has no baseline to compare against" {
              withRoot (fun root ->
                  // Arrange — never logged, and nothing outside the log is
                  // consulted to invent one
                  root |> skill "demo" $"- {words 4}\n"

                  // Act
                  let result = root |> skillRefiner [ "demo"; "ratio" ]

                  // Assert
                  Expect.equal result.ExitCode 0 "a missing baseline is a fact, not a failure"
                  Expect.stringContains result.Stdout "no baseline" "and it says so rather than inventing one"
                  Expect.stringContains result.Stdout "1 rule of 5 words" "density needs no baseline to be measurable")
          }

          test "counts the rules a skill states, not only the words it spends" {
              withRoot (fun root ->
                  // Arrange — two rules carrying ten words each
                  root |> skill "demo" $"- {words 9}\n- {words 9}\n"
                  root |> loggedSized "demo" [ 20, "compacted: cut it back" ]

                  // Act
                  let result = root |> skillRefiner [ "demo"; "ratio" ]

                  // Assert
                  Expect.equal result.ExitCode 0 $"should succeed, said: {result.Stderr}"
                  Expect.stringContains result.Stdout "2 rules at 10 words each" "the second axis, alongside the words")
          }

          test "skips fenced code, whose lines are list items by shape alone" {
              withRoot (fun root ->
                  // Arrange — one rule, plus a workflow snippet whose YAML
                  // sequence entries are indistinguishable from bullets
                  // (add-devcontainer embeds exactly this)
                  root
                  |> skill
                      "demo"
                      "- the only rule\n\n```yaml\nsteps:\n  - uses: actions/checkout@v7\n  - uses: devcontainers/ci@v0.3\n```\n"

                  root |> loggedSized "demo" [ 10, "compacted: cut it back" ]

                  // Act
                  let result = root |> skillRefiner [ "demo"; "ratio" ]

                  // Assert
                  Expect.stringContains result.Stdout "1 rule of" "the fenced YAML is not three more rules")
          }

          test "aborts when the skill has no SKILL.md to measure" {
              withRoot (fun root ->
                  // Arrange — a skill directory and nothing in it (a1d87eb)
                  root |> bareSkill "demo"

                  // Act
                  let result = root |> skillRefiner [ "demo"; "ratio" ]

                  // Assert
                  Expect.equal result.ExitCode 1 "should fail cleanly rather than crash"
                  Expect.stringContains result.Stderr "no SKILL.md" "the message says what is missing")
          } ]

/// The two trees a skill can live in: the config root the binary ships in, and
/// the session repo's `.claude/`. Everything else in the suite exercises the
/// former; these pin how the latter is found and told apart.
let private treeTests =
    testList
        "trees"
        [ test "resolves a name to the session repo's .claude/skills before the config tree's" {
              withRoot (fun root ->
                  // Arrange — the same name in both trees, at sizes that tell
                  // them apart in the entry written
                  root |> skill "demo" (words 42)
                  root |> projectSkill "demo" (words 7)

                  // Act
                  let result = root |> skillRefiner [ "demo"; "log"; "creation" ]

                  // Assert
                  Expect.equal result.ExitCode 0 $"should succeed, said: {result.Stderr}"

                  Expect.stringContains
                      (root |> projectHistoryFile "demo" |> Option.defaultValue "")
                      "· 7 words · created"
                      "the project skill took the entry"

                  Expect.isNone (root |> historyFile "demo") "and the config tree's skill of that name was left alone")
          }

          test "a path names the skill directory outright, reaching a shadowed one" {
              withRoot (fun root ->
                  // Arrange — the project shadows the name, and the caller means
                  // the config tree's skill anyway
                  root |> skill "demo" (words 42)
                  root |> projectSkill "demo" (words 7)

                  // Act — relative to the session repo the CLI runs from
                  let result = root |> skillRefiner [ "../skills/demo"; "log"; "creation" ]

                  // Assert
                  Expect.equal result.ExitCode 0 $"should succeed, said: {result.Stderr}"

                  Expect.stringContains
                      (root |> historyFile "demo" |> Option.defaultValue "")
                      "· 42 words · created"
                      "the path bypassed the lookup"

                  Expect.isNone (root |> projectHistoryFile "demo") "and the project skill was not touched")
          }

          test "rates a project skill by its log alone when the project keeps no README table" {
              withRoot (fun root ->
                  // Arrange — one run logged, and only the config root has a
                  // README, which must not be consulted for a project skill
                  root |> projectSkill "demo" (words 100)
                  root |> projectLogged "demo" [ "retro clean" ]

                  // Act
                  let result = root |> skillRefiner [ "demo"; "maturity" ]

                  // Assert
                  Expect.equal result.ExitCode 0 $"should succeed, said: {result.Stderr}"
                  Expect.stringContains result.Stdout "log supports 🧪 Experimental" "the log still rates it"
                  Expect.stringContains result.Stdout "no README table" "and the absence of a table is said, not read as unlisted"
                  Expect.isFalse (result.Stdout.Contains "update the README row") "there is no row to update"

                  Expect.stringContains
                      result.Stdout
                      "carries the feedback footer"
                      "so the footer the rating calls for is stated outright")
          }

          test "compares a project skill against the table in the README beside its skills" {
              withRoot (fun root ->
                  // Arrange — the project's table overclaims
                  root |> projectSkill "demo" (words 100)
                  root |> projectLogged "demo" [ "retro clean" ]
                  root |> projectListed "demo" "🟢 Usable"

                  // Act
                  let result = root |> skillRefiner [ "demo"; "maturity" ]

                  // Assert
                  Expect.equal result.ExitCode 0 $"should succeed, said: {result.Stderr}"
                  Expect.stringContains result.Stdout "README says 🟢 Usable" "the project's claim is quoted back"

                  Expect.stringContains
                      result.Stdout
                      "update the README row to 🧪 Experimental"
                      "and the row edit is proposed against it")
          }

          test "explains the log it leaves in a project, in a README beside the project's skills" {
              withRoot (fun root ->
                  // Arrange
                  root |> projectSkill "demo" (words 7)

                  // Act
                  let result = root |> skillRefiner [ "demo"; "log"; "creation" ]

                  // Assert
                  Expect.equal result.ExitCode 0 $"should succeed, said: {result.Stderr}"
                  let seeded = root |> projectSkillsReadme |> Option.defaultValue ""

                  Expect.stringContains seeded "HISTORY.md" "the explainer covers the file the run left behind"

                  Expect.stringContains
                      seeded
                      "github.com/NicoVIII/claude-config"
                      "and says where the convention came from, which nobody in that repo can look up"

                  Expect.stringContains
                      result.Stdout
                      "commit it with the skill"
                      "the seeded file is untracked there, so the caller is told to commit it")
          }

          test "names the skills already beside the one it seeds a table for" {
              withRoot (fun root ->
                  // Arrange — two skills predating the one being logged, which
                  // the table seeding plants has no rows for either
                  root |> projectSkill "demo" (words 7)
                  root |> projectSkill "triage" (words 7)
                  root |> projectSkill "Archivist" (words 7)

                  // Act
                  let result = root |> skillRefiner [ "demo"; "log"; "creation" ]

                  // Assert
                  Expect.equal result.ExitCode 0 $"should succeed, said: {result.Stderr}"

                  Expect.stringContains
                      result.Stdout
                      "2 other skills beside it, with no row yet: Archivist, triage"
                      "nothing else in the loop reaches a skill that is never logged, and `demo` has its own maturity run"

                  Expect.stringContains
                      result.Stdout
                      "rates each; its summary and suggested model are yours to judge"
                      "and the rung is all maturity supplies, so the judged columns are not read off it")
          }

          test "says nothing about other skills when the one being logged is the only one there" {
              withRoot (fun root ->
                  // Arrange
                  root |> projectSkill "demo" (words 7)

                  // Act
                  let result = root |> skillRefiner [ "demo"; "log"; "creation" ]

                  // Assert
                  Expect.equal result.ExitCode 0 $"should succeed, said: {result.Stderr}"

                  Expect.isFalse
                      (result.Stdout.Contains "no row yet")
                      "a project's first skill leaves no backlog to work through")
          }

          test "seeds a maturity table the rating reader then asks to fill in" {
              withRoot (fun root ->
                  // Arrange — a logged run in a project that has never had a
                  // table, so the one it is rated against is the seeded one
                  root |> projectSkill "demo" (words 100)
                  root |> skillRefiner [ "demo"; "log"; "retro"; "clean" ] |> ignore

                  // Act
                  let result = root |> skillRefiner [ "demo"; "maturity" ]

                  // Assert
                  Expect.equal result.ExitCode 0 $"should succeed, said: {result.Stderr}"

                  Expect.stringContains
                      (root |> projectSkillsReadme |> Option.defaultValue "")
                      "| Skill | Summary | Suggested model | Maturity |"
                      "seeding leaves a table to list the skill in"

                  Expect.isFalse (result.Stdout.Contains "no README table") "which the rating reader finds"

                  Expect.stringContains
                      result.Stdout
                      "add a README row at 🧪 Experimental"
                      "and asks for the row the log cannot write itself"

                  Expect.stringContains
                      result.Stdout
                      "a suggested model judged from what its most demanding mode needs"
                      "naming the column nothing else in the loop records")
          }

          test "seeds nothing for a skill of this config's own tree, even where its table is missing" {
              withRoot (fun root ->
                  // Arrange
                  root |> withoutConfigTable
                  root |> skill "demo" (words 7)

                  // Act
                  let result = root |> skillRefiner [ "demo"; "log"; "creation" ]

                  // Assert
                  Expect.equal result.ExitCode 0 $"should succeed, said: {result.Stderr}"
                  Expect.isFalse (result.Stdout.Contains "seeded") "nothing was planted"

                  Expect.isNone
                      (root |> configSkillsReadme)
                      "and no explainer meant for a project appeared in the config tree")
          }

          test "logs a config worktree's skill, named by its directory, there and seeds nothing" {
              withRoot (fun root ->
                  // Arrange — a worktree of the config, beside the live root
                  // the binary ships in
                  root |> withoutConfigTable
                  root |> skill "demo" (words 7)
                  root |> skill "other" (words 7)
                  let worktree = root |> configWorktree

                  // Act
                  let result = root |> skillRefinerIn worktree [ "skills/demo"; "log"; "creation" ]

                  // Assert
                  Expect.equal result.ExitCode 0 $"should succeed, said: {result.Stderr}"

                  Expect.stringContains
                      (fileIn worktree "skills/demo/HISTORY.md" |> Option.defaultValue "")
                      "· 7 words · created"
                      "the worktree's skill took the entry"

                  Expect.isNone (fileIn worktree "skills/README.md") "a checkout of the config is not a project"
                  Expect.isFalse (result.Stdout.Contains "seeded") "and nothing claimed to have planted one"
                  Expect.isNone (root |> historyFile "demo") "the live tree was left alone")
          }

          test "resolves a bare name in a config worktree to that worktree's skill" {
              withRoot (fun root ->
                  // Arrange
                  root |> skill "demo" (words 7)
                  let worktree = root |> configWorktree

                  // Act
                  let result = root |> skillRefinerIn worktree [ "demo"; "log"; "creation" ]

                  // Assert
                  Expect.equal result.ExitCode 0 $"should succeed, said: {result.Stderr}"
                  Expect.isSome (fileIn worktree "skills/demo/HISTORY.md") "a run in the worktree means its tree"
                  Expect.isNone (root |> historyFile "demo") "not the live one, outside the commit being prepared")
          }

          test "rates a config worktree's skill against the worktree's own table" {
              withRoot (fun root ->
                  // Arrange — the row exists only in the worktree's table, so
                  // finding it proves which file was read
                  root |> skill "demo" (words 100)
                  root |> logged "demo" [ "retro clean" ]
                  let worktree = root |> configWorktree
                  listedIn worktree "demo" "🟢 Usable"

                  // Act
                  let result = root |> skillRefinerIn worktree [ "demo"; "maturity" ]

                  // Assert
                  Expect.equal result.ExitCode 0 $"should succeed, said: {result.Stderr}"
                  Expect.stringContains result.Stdout "README says 🟢 Usable" "the worktree's table is the one read"
                  Expect.isFalse (result.Stdout.Contains "no README table") "not the project layout's absent one")
          }

          test "leaves a project's own explanation of its skills alone" {
              withRoot (fun root ->
                  // Arrange — a tree that already says something about its skills
                  root |> projectSkill "demo" (words 7)
                  root |> writeProjectSkillsReadme "# Our skills\n\nRead before touching one.\n"

                  // Act — twice, since the second write is the one that would overwrite
                  root |> skillRefiner [ "demo"; "log"; "creation" ] |> ignore
                  let result = root |> skillRefiner [ "demo"; "log"; "retro"; "clean" ]

                  // Assert
                  Expect.equal result.ExitCode 0 $"should succeed, said: {result.Stderr}"

                  Expect.equal
                      (root |> projectSkillsReadme)
                      (Some "# Our skills\n\nRead before touching one.\n")
                      "the project's own text survived"

                  Expect.isFalse (result.Stdout.Contains "seeded") "and nothing claimed to have planted one")
          }

          test "seeds the explainer for a project skill whose first entry is a retro, not a creation" {
              withRoot (fun root ->
                  // Arrange — a skill written by hand, never logged as created
                  root |> projectSkill "demo" (words 7)

                  // Act
                  let result = root |> skillRefiner [ "demo"; "log"; "retro"; "clean" ]

                  // Assert
                  Expect.equal result.ExitCode 0 $"should succeed, said: {result.Stderr}"
                  Expect.isSome (root |> projectSkillsReadme) "the explainer does not depend on how the log began")
          } ]

let private dispatchTests =
    testList
        "dispatch"
        [ test "rejects an unknown command" {
              withRoot (fun root ->
                  // Arrange
                  root |> skill "demo" "some prose"

                  // Act
                  let result = root |> skillRefiner [ "demo"; "summarise" ]

                  // Assert
                  Expect.equal result.ExitCode 1 "should fail"
                  Expect.stringContains result.Stderr "unknown command" "the message names the problem")
          }

          test "prints usage when a command is missing its arguments" {
              withRoot (fun root ->
                  // Arrange
                  root |> skill "demo" "some prose"

                  let cases =
                      [ []
                        [ "demo" ]
                        [ "demo"; "log" ]
                        [ "demo"; "log"; "retro" ]
                        [ "demo"; "log"; "retro"; "minor" ]
                        [ "demo"; "log"; "fix"; "small" ]
                        [ "demo"; "log"; "compacted" ]
                        [ "demo"; "maturity"; "extra" ] ]

                  // Act & Assert
                  for args in cases do
                      let result = root |> skillRefiner args
                      let described = if List.isEmpty args then "no arguments" else String.concat " " args
                      Expect.equal result.ExitCode 1 $"'{described}' should fail"
                      Expect.stringContains result.Stderr "usage:" $"'{described}' should print usage")
          } ]

let tests =
    testList "cli" [ logTests; maturityTests; ratioTests; treeTests; dispatchTests ]
