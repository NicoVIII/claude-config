---
name: skill-retro
description: Review a skill run from this session against its SKILL.md and turn observed friction into skill edits. Use right after a skill executed — when I say skill retro, review that skill run, or want to improve or refine a skill based on how the run went.
---

Improve the skill that ran in this session, using the transcript as evidence.

## Scope

Review the most recent skill run in this session — the skill that executed, not a skill it took as an argument — or the skill named as argument. A completed skill-retro run is itself a valid subject — the expected reading when every other skill run in the session is already retro'd. The transcript is the evidence base — never review a skill from its text alone. If the argument names a real skill that did not run this session, say so and stop; a name matching no skill is a misspelling, so resolve it to the nearest skill that did run, say which you took it as, and continue.

One retro covers one skill's friction — don't go hunting for another skill's. Where an edit lands is a separate question: put each one where the rule it changes actually lives, shared file or not.

## Collect evidence

Walk the run and collect observed friction only:

- Steps skipped, reordered, or worked around — and why
- Places the agent had to guess or ask because an instruction was ambiguous
- Knowledge re-derived during the run (commands, flags, environment quirks) that the skill could state once
- Corrections the user made mid-run
- Trigger mismatch: the skill fired when it shouldn't have, or had to be invoked manually when its description should have caught the request
- What the run left behind — when it wrote to a shared script, log, or README table, run that file's readers before making any edits and check they still agree
- What the run paid to read — output pulled wholesale where a flag or grep would have trimmed it, measured with `wc -c` rather than estimated; a cost the skill pays every run is friction even where the run reached a good result
- Anything the run's feedback footer surfaced

## Propose

Present each finding as a concrete edit — quote current text, show the replacement. A clean run proposes nothing — say so.

What counts as a finding:

- Mark anything not backed by the transcript as speculative, and weigh what a finding costs in prose against the friction it prevents: if its absence changed no outcome this run and the rule is generic good practice rather than something this repo or this skill specifically gets wrong, it isn't a finding.
- Friction the skill cannot fix — a broken devcontainer, an upstream tag that moves, a repo convention that no longer holds — is neither a finding nor a log line: after the findings, propose it as an issue on the repo under review, and ask whether to file it.
- Every numbered finding must carry an edit — a note with no edit goes in a sentence after the list, and an edit you have a case *against* stays numbered, the case argued inside the item.

How each edit is written:

- Put it in the file where its rule lives: the reviewed SKILL.md only when no other skill or task would need the rule, otherwise its general home (CLAUDE.md, a reference file, the repo's docs).
- The replacement instructs its executor, at the generality of the skill's scope; what justifies it, and the reviewed run's own tools, versions and commands, go in the commit message.
- Before writing a patch, check the friction's history in `HISTORY.md` and the git log of the skill's directory, then take the rung of `~/.claude/references/prose-ladder.md` that fits — read it unless its text is already verbatim in this session, and never from memory. When the rule at fault, or the one missing, belongs in a standing instruction — `CLAUDE.md`, an `AGENTS.md`, a standard, a file in `references/`, or memory — also grep `~/.claude/references/instructions-history.md` for its file and mechanism: a match there is an earlier sighting like one in `HISTORY.md`. Name the stronger rungs you ruled out, and why, inside the finding; rungs 3–5 are whole-skill moves no single finding proposes, so rule on them once for the skill rather than per finding.
- Repeated friction from one mechanism is evidence against the mechanism, not its phrasing — reach past rewording for the ladder's remove and move-out rungs.

Which come first, and which wait:

- Rank findings by how much friction each caused, except that a mechanism whose `HISTORY.md` shows it failing again goes first.
- An edit that *adds* a rule waits for a second sighting on its first: name the mechanism in the retro's clause and log no fix against it, then patch it when a later run hits the same thing. Name the mechanism, not the symptom: a later retro can only match a recurrence against wording it recognises.
- Fix on first sighting anyway when I corrected it mid-run, when the fix removes text, or when the text is certainly wrong — it contradicts itself, points at something that no longer exists, or would steer a run that follows it correctly to a worse answer.

Write edits for the skill's suggested model in the maturity table where its skills live — `~/.claude/skills/README.md`, or a project's `.claude/skills/README.md`; a skill no table lists is written for the model `~/.claude/references/skill-conventions.md` names — not the possibly stronger model running the retro: don't compress what the target model would need spelled out.

## Apply

Ask which edits to apply in plain prose, taking a free-form pick ("all", "1 and 3", "2 but reword X"); if `AskUserQuestion` is used anyway, its option slots must never become the only place the findings live. Record declined findings and the reason in the commit message.

Log the reviewed run as two entries, one before the edits and one after — every command below is `~/.claude/tools/skill-refiner.sh <skill> log …`, run from the session repo's working directory: the script names the entry's repo, and resolves `<skill>`, from the git toplevel it is run in. Change directory only for the commit. A line logged wrong and not yet committed is fixed in place; a committed line stands. If the script cannot run, `~/.claude/references/skill-conventions.md` gives the line to append by hand. `<skill>` resolves to the session repo's `.claude/skills/<skill>` before `~/.claude/skills/<skill>`; pass the skill's directory path instead when the name is shadowed, and check the echoed `logged to` path is the tree you meant. Both entries go in the same commit as the skill edits, in the repo that holds the skill — a project skill in the session repo, under that repo's checks; a global one in `~/.claude`, where the pre-commit hook, not `just check`, is what the commit owes there: a commit of only Markdown and skills triggers none of it, so review the diff and commit. A retro commit touching only SKILL.md means this step was skipped.

**After the pick and before editing**, grade the run: `log retro clean`, `log retro minor '<one line>'`, or `log retro major '<one line>'`. The pick decides which findings defer, and the log is append-only — grade before it and the clause cannot name them. Grade by the damage done, not by what caused it: `clean` — nothing was left to pin down; `minor` — issues that didn't much hinder a good result (a guessed format, a stale reference, a correction absorbed without derailing, an unstated case you resolved correctly); `major` — big issues, up to a wrong outcome or an aborted run. When unsure, take the worse grade. Write the entry even when the run was clean.

With that entry written, assess maturity: `~/.claude/tools/skill-refiner.sh <skill> maturity` rates the skill from its `HISTORY.md` and names the README edit that follows. Make the edit it names; where no table lists the skill it states the footer the rating calls for instead — check the SKILL.md matches.

**After the edits**, record what they did: `log fix small '<one line>'` or `log fix big '<one line>'`, once in the log of each skill whose `SKILL.md` they changed — the reviewed skill and any other the edits landed in, each graded on its own text. A skill that did not run gets the fix entry alone, with no retro entry, its clause naming the retro it came from. Big means the runs before this edit no longer vouch for the skill — a mechanism replaced, a step added or removed, a contract changed; small means the procedure is intact and only its wording moved. Between the two — a step's command swapped, a destination added, a rule's scope widened — ask whether a correct run under the old text would already have done what the new text says. If it would, the edit only made that explicit: `small`. If it would not, earlier runs never exercised the new decision: `big`. Still unsure, take `big`. A big fix ends the 🛡️ Battle-tested streak and a major retro the 🟢 Usable one; a small fix ends neither. A run that needed no edits logs no fix.

**For each finding whose rule belongs in a standing instruction** — applied, declined, or deferred — also append one line to `~/.claude/references/instructions-history.md`, so that `/instructions-retro` and later retros of other skills count the sighting:

```
- <YYYY-MM-DD> · <session repo> · <source file> · <fixed|declined|deferred> · <mechanism in a few words> (/<reviewed skill>)
```

Commit it in `~/.claude`, with the skill edits when they land there too. A finding against the skill's own text gets no line.

The `log fix` entry reports accretion — pass its lines on without acting on them; acting on the ratio is `/skill-compact`'s separate pass.
