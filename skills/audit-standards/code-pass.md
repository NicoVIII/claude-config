# Code pass

Read this at step 4 of `SKILL.md`. It holds existing code to the **code standards**: `code-style.md`, `architecture.md`, `testing.md` and `server-backend.md`, each only where its opening condition fits the repo. Judging a whole repo against all their rules gives vague findings that differ between runs, so an audit checks only the rules that changed. Everything older is one baseline issue.

## Which mode

Look for the baseline issue: `gh issue list --state all --search "\"Code baseline\" in:title" --json number,state,stateReason,title`.

- **None:** propose one (below), and check no code. That holds for a repo with an old pin too: earlier pins moved with the code unchecked. Don't read the code standards: which ones apply is in the third line of each (`git -C <standards> show $target:<file> | sed -n 3p`).
- **Open:** check no code. Modules still unticked are worked off against the version the pin moves to, so they cover the changed rules: report the issue under *covered*. Where modules are already ticked, propose under *extend* a checklist item that names the changed rules and those modules.
- **Closed, whether completed or not planned:** check the changed rules (below).

A repo without code has no code pass: *n/a*.

## The baseline issue

Title: `Code baseline: check existing code against the standards, module by module`. The scope label is `code-quality`. By `github.md` the body holds:

- the goal, and the code standards that apply here, linked;
- a checklist of the repo's own modules, slices or packages, each small enough for one session;
- that each module is judged by *Judging* below, linked at `https://github.com/NicoVIII/claude-config/blob/main/skills/audit-standards/code-pass.md`, and against the standards as pinned when that module is worked on;
- the rules a linter can check, as the first item: turning them on settles them for every module at once.

Where the repo already has an issue for reviewing its code, extend that one and put `Code baseline` in its title instead of filing a second.

## Checking the changed rules

1. List them: `git -C docs/standards diff HEAD $target -- code-style.md architecture.md testing.md server-backend.md`. Skip a rule that was only reworded or loosened.
2. Skip a rule an open issue proposes to change (`gh issue list -R NicoVIII/standards --state open`), and name it in the report with that issue.
3. A rule a linter can check becomes one concern: turn the lint rule on and migrate what it reports. Count the hits, don't judge them one by one.
4. For each remaining rule, search for the patterns that would break it, then judge the hits.

## Judging

- **Read what the repo already decided first:** `AGENTS.md` at every level. Before reporting a finding, search the rest of the docs and the open issues for its subject, as step 2 of `SKILL.md` does for a gap. A comment in the code is not an exception: it becomes a question to me.
- **A pattern match is a lead, not a finding.** Read the code around it and its callers. On the trial run most fallbacks that looked like hidden failures were fine.
- **A finding names a rule, a `file:line`, and what goes wrong there.** A borderline case is dropped, not listed as a maybe.
- **Judge size by what a function does,** not by a line count: a long route table is fine.
- **Group by rule:** one concern per rule, not one per place.
- **Generated code is out.** Tests are held to `testing.md`, and to `code-style.md` only for rules a linter checks.
- **State the coverage:** what was searched, what was read, what was not.

The concerns go into steps 4 and 5 of `SKILL.md` like any other. Where the repo's `AGENTS.md` names an issue that collects findings about code, they go there as one comment, except those large enough for an issue of their own.

*(Untested: the judging rules come from one trial run on tcg-card-collector. No check of changed rules on a pin move has been run yet.)*
