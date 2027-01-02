# Instruction sightings

Append-only log written by `/instructions-retro`, and by `/skill-retro` when a skill run's friction traces to a standing instruction: one line per finding about a standing instruction (CLAUDE.md, AGENTS.md, `standards/`, `references/`, memory), so a rule-adding edit can wait for a second sighting of the same mechanism. Format and outcomes are defined in [`skills/instructions-retro/SKILL.md`](../skills/instructions-retro/SKILL.md).

In entries up to 2026-12-27, `.claude` is the repo now logged as `claude-config`.

- 2026-10-23 · scripts · CLAUDE.md · helped · asking surfaced toolchain choice (new vs old Roc compiler) agent would have defaulted wrong
- 2026-10-23 · scripts · CLAUDE.md · helped · question-answered-with-question rule held off implementing; user then added scope
- 2026-10-23 · scripts · CLAUDE.md · deferred · merge rule silent when user's uncommitted edits block switching to default branch (worked around via branch -f fast-forward)
- 2026-11-12 · .claude · — · clean · opinion on the bash/F# seam, then feature-probe ported to F#; no correction, conflict, harm or ignored rule
- 2026-11-15 · .claude · memory/handoffs-as-issues.md · fixed · sweep-issue rule let items that wait on an event into an issue; rule moved to standards/github.md
- 2026-11-28 · Administration · CLAUDE.md · fixed · merge rule silent when a worktree session blocks git on the main checkout (2nd sighting); ExitWorktree step added, other blockers surfaced, memory note removed
- 2026-11-28 · Administration · docs/base-info.md · fixed · Zensical detail duplicated issue #110; cut to a pointer
- 2026-11-28 · Administration · CLAUDE.md · deferred · "be critical" rule ignored: issue's own docsify recommendation relayed without weighing it
- 2026-11-28 · Administration · CLAUDE.md · helped · question-answered-with-question rule held off switching renderer
- 2026-11-28 · Administration · AGENTS.md · helped · service checklist covered all wiring places for the guide stack
- 2026-11-28 · Administration · standards/commit-messages.md · deferred · area prefix that is also a CC type (docs:) not settled by the rule; written, then amended
- 2026-11-28 · Administration · CLAUDE.md · helped · worktree merge step (ExitWorktree keep, then merge) ran cleanly for #81
- 2026-11-28 · Administration · CLAUDE.md · helped · branch-naming rule caught EnterWorktree's worktree-<slug> default; renamed to 81-entry-points
- 2026-11-29 · scripts · standards/repo-setup.md · skipped · devcontainer pin bump done without reading it; lock refresh it requires was moot (option-only change)
- 2026-11-29 · scripts · — · clean · assessment and handoff outside the skill run followed CLAUDE.md, AGENTS.md and README without friction
- 2026-12-12 · SimpleOptics · standards/repo-setup.md · fixed · "pinned in devcontainer.json and nowhere else" read as forbidding package-manager tool manifests; now one place per version (/audit-standards)
- 2026-12-12 · SimpleOptics · standards/README.md · fixed · submodule mount read as owed by every repository; now stated as optional (/audit-standards)
- 2026-12-12 · SimpleOptics · standards/repo-setup.md · deferred · "every tool version" does not say whether a tool run on the fly (npx <tool>) counts (/audit-standards)
- 2026-12-21 · understaffed · AGENTS.md · deferred · settled decision lived only in a closed issue's plan (#10); reuse rule steered review into proposing to reverse it (Pulse for StockingPace), caught two turns later
- 2026-12-21 · understaffed · standards/testing.md · skipped · test-placement review done without reading it; recommendations matched it
- 2026-12-24 · devcontainer-features · standards/documentation.md · deferred · README badges do not say whether devcontainer features count as a public library, nor where a badge goes in a generated README (/audit-standards)
- 2026-12-24 · devcontainer-features · standards/repo-setup.md · deferred · "every language has a formatter" does not say what applies where none exists, as with Amber (/audit-standards)
- 2026-12-25 · scripts · standards/language-choice.md · deferred · "no branching" does not say whether a bare argument-count check counts (/audit-standards)
- 2026-12-25 · scripts · standards/language-choice.md · deferred · "where code runs" names a CI job or a devcontainer, so scripts run on the host fit neither (/audit-standards)
- 2026-12-25 · scripts · standards/repo-setup.md · deferred · no test for when a native install counts as "hand-rolled" (/audit-standards)
- 2026-12-25 · .claude · CLAUDE.md · fixed · merge rule silent when the main checkout is on another branch (2nd sighting, after scripts 2026-10-23); temporary worktree on the default branch added
- 2026-12-25 · .claude · memory/claude-config-watch-items.md · fixed · trigger to raise two checks had fired and was read without raising them; pointed at a renamed file; checks answered, note deleted
- 2026-12-25 · .claude · CLAUDE.md · deferred · "ask before assuming": assumption about a name was stated, but the whole answer was built on it instead of looking it up; rule already covers it
- 2026-12-25 · .claude · standards/github.md · deferred · "work is tracked in issues" ignored: rollout plan went only into memory until the user asked how reliable that is
- 2026-12-25 · .claude · CLAUDE.md · deferred · landing-mode query answers 403 on a private repo without Pro, and the rule does not say what that means; local merge assumed silently
- 2026-12-25 · .claude · standards/AGENTS.md · helped · "never name private repositories" kept their names out of a public issue
- 2026-12-26 · tcg-card-collector · standards/language-choice.md · fixed · "no branching" did not say whether a guard counts (2nd sighting, after scripts 2026-12-25); a guard that skips one command or stops the script does not (/audit-standards)
- 2026-12-26 · tcg-card-collector · standards/repo-setup.md · deferred · "formatted only where a formatter covers them" reads as permission or as duty (/audit-standards)
- 2026-12-26 · tcg-card-collector · standards/repo-setup.md · deferred · one place per tool version does not say how a Dockerfile that builds the shipped image gets its versions (/audit-standards)
- 2026-12-26 · .claude · standards/language-choice.md · deferred · does not say whether justfile recipe bodies count as scripts (/audit-standards)
- 2026-12-26 · .claude · standards/github.md · deferred · "other labels say where the work lands" excludes GitHub's default labels and the ones bots create (/audit-standards)
- 2026-12-26 · .claude · standards/github.md · deferred · Labels wants AGENTS.md to say which type carries the scope labels, which Foundation scopes already says (/audit-standards)
- 2026-12-26 · .claude · standards/repo-setup.md · deferred · "a linter where a good one exists" names no test for good (/audit-standards)
- 2026-12-27 · advent-of-code · standards/github.md · fixed · "reads as currently true" applied to the session's own partial work; finished half cut from the issue's title and body
- 2026-12-27 · advent-of-code · standards/testing.md · skipped · workflow change checked by hand (actionlint, SHA comparison) without reading it; no harm seen
- 2026-12-27 · advent-of-code · AGENTS.md · helped · line on filling an empty docs/standards/ gave the fix when reading the standards failed
- 2027-01-02 · understaffed · CLAUDE.md · fixed · landing-mode query answers 403 on a private repo without Pro (2nd sighting, after .claude 2026-12-25); it now says that no such rule can exist there
- 2027-01-02 · understaffed · standards/architecture.md · fixed · "illegal states" rule listed flag, optional field and string, read as its whole scope; a phase worked out from two lists slipped through until the user objected
- 2027-01-02 · understaffed · CLAUDE.md · fixed · "a finished step to review" made the user ask what reviewing expects of them; word removed
- 2027-01-02 · understaffed · standards/architecture.md · fixed · no rule against a central function that names everything using it; rule on shared features added mid-session
- 2027-01-02 · understaffed · standards/github.md · declined · closed issue that handed its question on was still named elsewhere as the place for results
- 2027-01-02 · understaffed · references/standards-edits.md · deferred · standard edited from a project session without reading it: nothing loaded there mentions it, so unaudited commits went unreported
- 2027-01-02 · understaffed · AGENTS.md · deferred · says mise exec but not the dev features; bare cargo clippy compiled Bevy a second time
- 2027-01-02 · understaffed · CLAUDE.md · deferred · docs pass before each commit ignored: README still said nobody can pay when serving was handed over; rule already covers it
- 2027-01-02 · understaffed · standards/github.md · skipped · issues edited, commented on and closed without reading it; no harm seen
- 2027-01-02 · understaffed · AGENTS.md · helped · check question per step had the user look at the code, and explicit customer phases came out of it
- 2027-01-02 · understaffed · CLAUDE.md · helped · question-answered-with-question rule held off implementing twice (use_aimed, shadows)
- 2027-01-02 · understaffed · standards/AGENTS.md · helped · "never name private repositories" kept the project out of a public commit message
