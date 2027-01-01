---
name: merge-bumps
description: Assess and safely merge the dependency PRs Renovate and Dependabot opened in the current repo — merge bumps that green CI with a real test suite actually verifies, flag the rest with test or manual-verification guidance. Use when I ask to merge/triage Renovate or Dependabot PRs, clear dependency bumps, merge a lockfile refresh, or handle bot dependency updates in this repo.
---

Assess the current repo's open Renovate and Dependabot PRs, merge the ones a real test suite actually verifies, and flag the rest with a way to make them safe.

Scope is the current repo only. `prioritize` finds *which* repos have bumps waiting; this handles *one* repo's bumps in depth — run it after you've cd'd into the target.

## Gather

Run `~/.claude/skills/merge-bumps/scripts/survey.sh`. It prints the repo's merge method, then a labelled block per open bot PR. No open PRs → it says so, and you stop. The header holds:

- `BOT`: `renovate` or `dependabot`.
- `LEVEL`: the worst member wins across a grouped PR. A pre-1.0 minor counts as major; a digest or anything else without a level is `unclear`.
- `CI`: of the workflows only. A commit status, such as Renovate's for the release age, can make it `pending` or `red`, but never `green`.
- `MERGE`, `FILES`.
- `REFRESH`: `no` for an ordinary bump, which is never held back for its age: the bot already waited, or it is a security fix, which skips the wait on purpose. A lockfile refresh takes in versions no bot waited for, so it may only merge once the youngest is 7 days old: `ready(<age>)`, `young(<age>)`, or `unknown(<why>)` where the survey cannot date it. It dates Gleam's `manifest.toml` only. Every Dependabot update of a devcontainer feature is a refresh too, because its lockfile takes in the newest version of every other feature.

Below it: `head:`, the surveyed commit; a `bump:` line per dependency; `missing:`, a version a lock-only Dependabot PR advertises but its diff does not add; `arrives:` with the release date of each version a refresh brings in; `range:`, where a bump changed a version range, with what the lockfile did; `superseded-by:` where another open Dependabot PR makes a Dependabot PR redundant, covering all its bumps from the same versions to the same or further ones, and no major standing in for a smaller step; and `notes:` links.

If it fails, fix the cause — don't fall back to hand-rolled `gh` queries, since the point is that every run classifies on the same facts.

The one judgement it deliberately leaves to you, decided once for the whole repo: **does CI run a real test suite?** Read `.github/workflows/*.{yml,yaml}` and look for a genuine test-runner step (`npm test`, `pytest`, `jest`, `vitest`, `go test`, `cargo test`, `dotnet test`, `mvn test`, …) — *not* lint / typecheck / build / format alone. A task-runner step (`just test`, `make test`, `npm run ci`, `./scripts/test.sh`) is not an answer but a question: open the recipe it names, read the command underneath, and rule on that. This is the load-bearing check: if no workflow runs tests, green CI proves nothing and **every** bump is flagged as unverified.

## Classify

A bump of the `docs/standards` submodule is never classified or merged here: report it as `→ /audit-standards`. That pin moves only with an audit, and the audit's pin commit supersedes the PR.

Per PR, in order — first match wins:

1. A `missing:` line → stale: the diff no longer holds a bump the body advertises. Report it as one — `superseded-by` usually names its replacement — and don't merge. A lock-only diff without that line is an ordinary bump.
2. `CI=red` → `✗ red CI`. Name the failing check and a one-line excerpt (`gh run view <run-id> --log-failed`; expired logs 410, which Unstick answers). A broken bump needs code changes, not tests — out of scope here; flag and move on.
3. `CI=pending` → `⏳ pending` — skip this run, no verdict yet.
4. `REFRESH=young` → `⏳ too young` — name the youngest arrival and the day it turns 7 days old. `REFRESH=unknown` → `⚠ age unknown` — never offered for merging, however green; `/verify-bump <n>` dates it by hand.
5. **No real test suite** (from Gather) → `⚠ unverified` — green CI is meaningless without tests. `CI=none` gets the same verdict: no check ran on this PR, or every one ended neutral or skipped, so there is no CI result to weigh at all. Say which workflow filter or missing trigger kept CI off it.
6. `MERGE=dirty` → `⚠ needs rebase`; do not merge. `MERGE=blocked` means branch protection will refuse the merge — say so rather than trying.
7. `LEVEL=major` or `LEVEL=unclear` → `⚠ major` — breaking by design, and tests rarely cover intentional breakage. Exception: if every major member is a formatter or linter that a green CI step invokes, the bump is checked by running it, so it falls through to rule 8 and its verdict is `CI runs it directly`.
8. **Contradicts repo policy** → `⚠ policy` — even green + minor. Read `renovate.json` and `.github/dependabot.yml` if present: a bump matching an `ignore` rule, `ignoreDeps`, or a `packageRules` entry with `enabled: false` shouldn't merge (likely a config gap — offer to close it). For a **library**, also be wary of bumps that raise a dependency floor consumers must match (target framework, `FSharp.Core`, a declared minimum) — the library should keep working against the *old* version, so verify compatibility instead of bumping. Flag; do not merge.
9. A `range:` line → green CI tested the version in the lockfile, not the range. `did not move` or `moved in only …` → `⚠ unverified`: CI still ran the old version somewhere. `not read` → look the package up in `gh pr diff <n>`. `now at <version>` counts only if the old range did not allow that version; otherwise `⚠ unverified` too.
10. `MERGE=behind` → `⚠ needs rebase`: the base branch only accepts up-to-date branches, so the merge would be refused, and the green CI ran against an older base. Do not merge.
11. Otherwise → `✓ safe`, with one line naming what actually verified it. Green CI is evidence only about packages CI runs: a devcontainer or CI-image bump no job builds, and a runtime dependency no test imports, are safe on level but unexercised in fact. Say which — `tests cover it` or `green CI doesn't reach this one` — rather than letting `✓` imply the suite ran it.

## Present & merge

List safe PRs, then flagged PRs grouped by reason. Ask **once** to merge the safe batch. If no PR is safe, say so, skip the merge ask, and go straight to the flagged report and the unstick confirmation — at most one question. On confirmation, merge each with the repo's method and delete the branch: `gh pr merge <n> --squash --delete-branch --match-head-commit <head>` (swap `--squash` for `--merge`/`--rebase` per the survey), with `<head>` from the survey. Bots update their PRs at any time, and the release dates hold only for the diff that was surveyed. If the head no longer matches, run the survey again and classify that PR anew. If GitHub refuses one because its branch is out of date, don't bypass it: move that PR to the Unstick batch. Where the base branch requires up-to-date branches, expect that for the rest of a batch once the first merge lands. Never touch a flagged PR.

For each **flagged** PR, make it actionable — state the reason, then:

- **major / unverified:** grep the repo for the package's import/use sites (`rg <package>`), pass on the survey's `notes:` links, and give a targeted manual-test suggestion for those sites plus what a covering test would assert. Do **not** write test files — this is guidance; `/verify-bump <n>` is the skill that actually runs it.
- **red CI:** the failing check + excerpt is enough; the fix is code, which you'd start deliberately.
- **needs rebase / pending / too young / stale:** the one-line note is enough.
- **age unknown:** name the lockfile.
- **policy:** say which rule it hits and offer to close it (`gh pr close <n> --comment ...`; Renovate takes that as "never propose this version again"); if it exposes a config gap — an ignore rule that should exist but doesn't — say so.

Anything written to GitHub (comments, reviews) ends with `🤖 Written by code assistant` on its own line; merges, branch deletions, bare `@dependabot` commands and a ticked Renovate checkbox need no marker.

Keep it dense — one verdict block per PR, no padding. Example:

```
✓ safe (3) — merge these?
  jest 29.6→29.7 · lodash 4.17.20→4.17.21 · npm group (2 minor)
⚠ major axios 0.27→1.0 — breaking by design
  used in: src/api/client.ts, src/auth.ts · changelog: <link>
  manual: exercise login + a GET; assert error shape (axios reworked errors)
  test gap: no test hits src/api/client.ts
⏳ lockfile refresh (#16) — gleam_time 1.13.0 is 6 days old, mergeable from 2027-01-01 19:19 UTC
✗ typescript 5.2→5.3 — CI red: `tsc`, 2 type errors in src/db.ts (excerpt) — needs code changes
⚠ policy FSharp.Core 10.0→10.1 — matches dependabot.yml ignore (/src); library must stay compatible with the old floor — close?
```

## Unstick

After reporting, collect the mechanical unstick actions and offer them as one batch (a second confirmation, separate from the merge batch):

- Ask for a rebase of each PR flagged needs-rebase, and of red-CI PRs whose logs have expired or whose last run used a stale toolchain — a fresh run beats chasing a gone log. Dependabot: post `@dependabot rebase` via `gh pr comment`. Renovate: tick the checkbox in the PR's body, which it reads instead of comments *(Untested — confirm on the first run that Renovate reacts to a body edited this way)*:
  ```sh
  body=$(gh pr view <n> --json body -q .body)
  ticked=${body/"- [ ] <!-- rebase-check -->"/"- [x] <!-- rebase-check -->"}
  [[ "$ticked" != "$body" ]] && gh pr edit <n> --body-file - <<<"$ticked"
  ```
  If nothing was ticked, the PR has no such checkbox: say so.
- Close every PR the survey marks `superseded-by` (`gh pr close <n> --comment ...`), in favour of the PR it names.

An empty batch is not a question: when nothing needs a rebase and nothing is superseded, say so in one line and end. Otherwise, on confirmation fire the batch, report what was posted and closed, and end — never wait or poll for the fresh CI runs; the next `merge-bumps` run picks up the results.

Don't start fixing broken bumps or writing tests unless I ask — deep verification of a single flagged bump is `/verify-bump`'s job.

---

This skill is not yet battle-tested. At the end of the run, say briefly whether any instruction above was ambiguous, wrong, or needed a workaround. If none was and I corrected nothing during the run, log it instead: from the session repo's working directory run `~/.claude/tools/skill-refiner.sh <this skill's name> log run`, then commit the `HISTORY.md` line it names, alone, in the repo that holds the skill. Where that script does not exist, skip the logging.
