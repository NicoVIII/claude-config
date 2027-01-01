---
name: instructions-retro
description: Review how standing instructions — CLAUDE.md, AGENTS.md, standards, references, memory — steered this session's plain-prompt work, and turn misleading or missing ones into edits. Use when I say instructions retro, retro this session, did my instructions help or mislead, or want to refine CLAUDE.md from how a run without a skill went.
---

Judge whether the instructions in context helped or misled this session's work, using the transcript as evidence, and propose edits to the files that hold them.

## Scope

The subject is the session's work done outside any skill. Friction that arose inside a skill run belongs to `/skill-retro` — name the skill, say to run that instead, and leave the friction out here. If the session did no work outside a skill, say so and stop.

Before collecting evidence, ask whether this repo's instruction files are in scope: its `CLAUDE.md` with the `AGENTS.md` files it imports, or its `AGENTS.md` where it has no `CLAUDE.md`, and its docs. Ask every run — some projects want them reviewed, others don't. The global sources are always in scope:

- `~/.claude/CLAUDE.md`
- `~/.claude/references/*.md` and `~/.claude/standards/*.md` that the session actually read
- memory: `MEMORY.md` in the project's memory directory and any memory recalled during the session

Only text that was in context counts. A rule the session never loaded cannot have steered it — don't review files the run never saw. A standard is the one case where never loading is itself evidence: when its line in `CLAUDE.md` named work the session did and the file was not read, that is an **Ignored** finding against the line, not against the standard. An unread standard whose outcome did not suffer is no finding: log it as `skipped`, since that count is what the Up move in Propose reads. *(Untested — skipped standards have been seen, but none yet with an outcome that suffered; the first such finding shows whether the line or the standard takes it.)*

## Collect evidence

Walk the transcript and record only these four kinds, each tied to the exact rule text and the turn where it showed:

1. **Correction** — I corrected the agent mid-run, and an in-scope rule caused the mistake, failed to prevent it, or should exist to prevent it.
2. **Conflict** — two in-scope sources gave contradictory instructions, and the agent had to pick one or ask.
3. **Followed into harm** — the agent obeyed a rule and the outcome was worse than ignoring it would have been.
4. **Ignored** — a rule clearly applied, the agent did not follow it, and the outcome suffered.

Also note a rule that visibly *prevented* a mistake the transcript shows the agent about to make — it vouches for that rule against a later removal.

Anything else — a rule that might have influenced a choice, generic good practice the run happened to follow — is speculation. Leave it out, or mark it speculative and propose no edit.

## Check the sighting log

`~/.claude/references/instructions-history.md` holds one line per past finding. For each finding, grep it for the mechanism — the way the instruction failed, not this run's symptom — and for the source file:

```sh
grep -i '<file or keyword>' ~/.claude/references/instructions-history.md
```

A match with the same mechanism makes this a second sighting.

## Propose

Present each finding as a concrete edit: quote the current text, show the replacement, name the file. Prefer, in this order:

1. Delete the rule.
2. Narrow or tighten it.
3. Move it to where it applies — so it loads exactly when its work comes up:
   - Down, when it loads more widely than it applies: a global rule that only one repo needs goes to that repo's `AGENTS.md` or a skill, and one that holds only for one kind of work goes to a standard, written by the rules in `~/.claude/standards/README.md`. Personal preferences never go into a project repo.
   - Up, when it applies more widely than it loads: a standard whose `CLAUDE.md` line is **Ignored** while its work comes up in most sessions is imported with `@standards/<file>` in place of the line — its words then load in every session, but its reading no longer depends on the line being acted on. That counts as adding text. Before proposing the import, count the standard's `skipped` and **Ignored** lines in the sighting log: once skips recur across sessions, or one did harm, propose instead exposing the standards as Agent Skills (portable across harnesses, loaded when their description matches), plus a hook in the main harness only for a standard whose skip did harm.
4. Add a rule — last resort.

An edit that **adds** text waits for a second sighting: on a first sighting, propose no edit, list it after the numbered findings as deferred, and log it. Apply on first sighting anyway when I corrected it mid-run, when the edit only removes text, or when the text is certainly wrong (it contradicts another source, points at something that no longer exists, or steers a correct follower to a worse answer).

Rank findings by how much friction each caused. A second sighting goes first. Write the replacement as an instruction to its reader; the justification goes in the commit message. A run with no findings proposes nothing — say so.

## Apply

Ask which edits to apply in plain prose and take a free-form pick ("all", "1 and 3", "2 but reword X").

Append one line per finding to the sighting log — applied, declined, or deferred — plus one `clean` line for a run with no findings, so the log also shows how often the skill runs:

```
- 2026-10-23 · <repo> · <source file> · <fixed|declined|deferred|helped|skipped|clean> · <mechanism in a few words>
```

`<repo>` is the name `skill-refiner` logs: `basename -s .git "$(git remote get-url origin)"` in the session's working directory, or the toplevel directory's name where there is no `origin`. The log is append-only: fix an uncommitted line in place, and leave committed lines as they are.

Then make the edits and commit each repo separately:

- `~/.claude` — the log plus edits to `CLAUDE.md` and `references/`. Markdown-only, so there are no checks: review the diff and commit with `git -C ~/.claude`. Record declined findings and the reason in the commit message.
- `~/.claude/standards` — a repository of its own inside `~/.claude`. Follow `~/.claude/references/standards-edits.md` before editing there: the edit is committed in that repo, and its moved pin goes into the `~/.claude` commit.
- Memory files are untracked — edit them and don't commit.
- A project repo — its own commit, under its own checks and commit conventions. Never push.

After editing `~/.claude/CLAUDE.md`, run `~/.claude/tools/claude-md-growth.sh`. When it reports the file over the trigger, suggest `/claude-md-compact` as a separate pass.
