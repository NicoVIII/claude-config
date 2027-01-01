# Skills

The skills in this folder, which of them suits what, and how they work
together. Start one by typing `/<name>`; most also start when a request matches
their description. What they need installed is under
[After cloning](../README.md#after-cloning).

Each folder follows the [Agent Skills](https://agentskills.io/specification)
layout, so a skill works in any agent that reads the standard, unless it has a
helper in `scripts/`: those need this repository's `lib/`. The `HISTORY.md`
beside a skill is this config's own addition, see
[The history log](../docs/design.md#the-history-log).

## Skills

### Repo upkeep

| Skill | Summary | Suggested model | Maturity |
| --- | --- | --- | --- |
| [`prioritize`](prioritize/SKILL.md) | Decide what to work on next across your GitHub repos. | Sonnet | 🟢 Usable |
| [`kickoff`](kickoff/SKILL.md) | Pick the one thing to start with in the repo you just entered. | Opus | 🟢 Usable |
| [`merge-bumps`](merge-bumps/SKILL.md) | Clear the Renovate and Dependabot PRs that are actually safe to merge. | Sonnet | 🧪 Experimental |
| [`verify-bump`](verify-bump/SKILL.md) | Land a dependency bump that green CI alone doesn't prove safe. | Opus | 🟢 Usable |
| [`groom`](groom/SKILL.md) | Clear the dead and duplicated issues out of one repo's backlog. | Opus | 🟢 Usable |
| [`scope-milestone`](scope-milestone/SKILL.md) | Say what the next milestone promises, and which issues it needs. | Opus | 🟢 Usable |
| [`review-branch`](review-branch/SKILL.md) | Have a fresh Claude, Kimi and GPT look for bugs in finished work before it lands. | Opus | 🚧 WIP |
| [`cut-release`](cut-release/SKILL.md) | Decide whether a release is due and which version, then ship it and check what arrived. | Opus | 🧪 Experimental |
| [`file-issue`](file-issue/SKILL.md) | File an issue someone could start cold, or refine a rough one to that bar. | Opus | 🟢 Usable |
| [`audit-standards`](audit-standards/SKILL.md) | File issues where a repo, its code included, falls short of the standards. | Opus | 🟢 Usable |

### Repo setup & toolchain

| Skill | Summary | Suggested model | Maturity |
| --- | --- | --- | --- |
| [`add-devcontainer`](add-devcontainer/SKILL.md) | Pin a repo's toolchain in a devcontainer and make CI take its versions from it. | Opus | 🧪 Experimental |
| [`add-dependency-updates`](add-dependency-updates/SKILL.md) | Set up Renovate and Dependabot in a repo so bumps arrive in mergeable batches. | Sonnet | 🧪 Experimental |
| [`upgrade-toolchain`](upgrade-toolchain/SKILL.md) | Move a pinned toolchain version across every place a repo pins it. | Sonnet | 🧪 Experimental |

`add-devcontainer` and `add-dependency-updates` run only when typed as `/add-devcontainer` and `/add-dependency-updates`: asking for a devcontainer in prose does not start them.

### Skill lifecycle

| Skill | Summary | Suggested model | Maturity |
| --- | --- | --- | --- |
| [`author-skill`](author-skill/SKILL.md) | Capture a session's workflow as a new skill, or refine an existing one. | Opus or Fable | 🟢 Usable |
| [`skill-retro`](skill-retro/SKILL.md) | Improve a skill right after running it, from observed friction. | Opus | 🟢 Usable |
| [`skill-compact`](skill-compact/SKILL.md) | Shrink a skill that has accreted more rules than it needs. | Opus | 🧪 Experimental |
| [`instructions-retro`](instructions-retro/SKILL.md) | Check whether `CLAUDE.md` and friends helped or misled a run without a skill. | Opus | 🟢 Usable |

### Session helpers

| Skill | Summary | Suggested model | Maturity |
| --- | --- | --- | --- |
| [`pick-model`](pick-model/SKILL.md) | Pick the cheapest Claude model that still fits the task. | Sonnet | 🟢 Usable |
| [`claude-md-compact`](claude-md-compact/SKILL.md) | Shrink `CLAUDE.md` when global preferences have accreted. | Opus | 🟢 Usable |

Maturity: 🚧 WIP → 🧪 Experimental → 🟢 Usable → 🛡️ Battle-tested — judged
from each skill's history log by `/skill-retro`; the promotion bars live in
[`tools/skill-refiner`](../tools/skill-refiner/Maturity.fs).

"Suggested model" is the model to *run* a skill with. Writing or refining a
skill is different — switch to the most capable model first; the threshold and
rationale live in
[references/skill-conventions.md](../references/skill-conventions.md).

## Workflows

Some skills are meant to run in sequence. These are starting points, not fixed
pipelines — each skill also stands alone.

**Setting a repo up** (once) — run `/add-devcontainer`, then
`/add-dependency-updates`.

**Working on repos** (every session)

```mermaid
flowchart LR
  P["/prioritize"] --> MD["/merge-bumps"] -- flagged --> VB["/verify-bump"]
  P --> G["/groom"] --> SM["/scope-milestone"] --> K
  P --> K["/kickoff"] --> I["implement<br/>(no skill)"]
  I -. new issues .-> FI["/file-issue"]
  SM -. gaps .-> FI
  I -- finished --> RB["/review-branch"] -- landed --> P
  RB -- release due --> CR["/cut-release"]
```

- Start with `/prioritize`, then `cd` into the repo it points at:
  - dependency bumps → `/merge-bumps`; for a flagged bump you still want
    to land, `/verify-bump <n>`
  - an issue list you can no longer hold in your head → `/groom`
  - no milestone, or one whose promise has drifted → `/scope-milestone`, which
    gives `/kickoff` its tier-3 focus; it grooms nothing itself, so run
    `/groom` first when it says the backlog can't carry a promise
  - a repo that predates a standard, or one that changed since → `/audit-standards`;
    for the GitHub settings of all your repos at once, its
    [`repo-settings.sh --all`](audit-standards/scripts/repo-settings.sh)
    reports the gaps, and `--fix` closes the ones with a single right answer
  - choosing what to start on → `/kickoff`
  - finished work, before it lands → `/review-branch`, which `CLAUDE.md`
    starts by itself. Kimi needs
    [OpenCode](https://opencode.ai) with an OpenCode Go plan, GPT the
    [Copilot CLI](https://docs.github.com/copilot/how-tos/copilot-cli), logged
    in, with Copilot Pro; whichever is missing is left out. Both services get
    the committed code: only of your own public repos, and of a private one
    after `git config review.openModels true` in it. Turn off model training
    in your Copilot settings before that
  - a finished milestone, or landed changes users don't have yet →
    `/cut-release`
  - issues that come out of the work → `/file-issue`, which also refines a
    rough one
- Doing the work is the one step no skill drives, deliberately: `/kickoff` and
  `/file-issue` both stop short of it, and `CLAUDE.md` already governs it in
  every session — a skill would restate those rules at a cost per run.
  Repo-specific mechanics (branching, how PRs land, which checks run) belong in
  that repo's `AGENTS.md` or its own `.claude/skills`.
- Issues noticed mid-work stay proposals until the run ends; once the change is
  landed, re-enter at `/kickoff` for the next one, or `/prioritize` when you are
  done in that repo.
- Renovate moves the tool versions `/add-devcontainer` pinned. For one it
  doesn't cover, or a move you don't want to wait for, run
  `/upgrade-toolchain`.

**Skills**

```mermaid
flowchart LR
  AS["/author-skill"] --> R[run the skill] --> SR["/skill-retro"] --> R
  SR -- over growth trigger --> SC["/skill-compact"] --> R
```

- **Capturing a workflow** — run `/author-skill` in the session that revealed
  it, while the context is fresh. A workflow specific to one project lands in
  that repo's `.claude/skills`.
- **Refining after use** — below 🟢 Usable the skill's footer settles it: a
  run that met friction, or that you corrected, gets `/skill-retro` in the same
  session; one that met none logs itself as a bare `run`. From 🟢 Usable up
  there is no footer, and only a reviewed run counts toward 🛡️ Battle-tested —
  run `/skill-retro` when a run felt off, or when you want the skill to earn
  the top rung. When it
  reports the skill over the growth trigger, run `/skill-compact` as a separate
  pass.
- **Project skills** work the same: run the commands from inside that repo, and
  the log, edits, and maturity table (`.claude/skills/README.md`) land beside
  the skill.

**Global preferences** — after a session worked from plain prompts rather than
a skill, run `/instructions-retro` to review how `CLAUDE.md`, `references/`,
memory, and optionally the project's own instruction files steered it; its
findings accumulate in `references/instructions-history.md`. `standards/`
files a session read are reviewed the same way. `/skill-retro` logs there too
when a skill run's friction traces to one of these files, so a weakness seen
once by each still counts as seen twice.

Run `/claude-md-compact` when `~/.claude/tools/claude-md-growth.sh` reports
`CLAUDE.md` over its trigger; `/instructions-retro` runs that check whenever it
edits the file. The trigger is growth since the last pass, not size, because
cutting alone does not hold the size down. Moving a rule that holds only for
one kind of work into a standard does, and the pass proposes those moves too.
