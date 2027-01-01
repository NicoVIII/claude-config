# Claude Code Config

Shared skills and configuration for Claude Code, versioned as `~/.claude`.
Primarily versioning my own setup, but meant to be usable by others —
fork it and make it yours.

## Skills

### Repo upkeep

| Skill | Summary | Suggested model | Maturity |
| --- | --- | --- | --- |
| [`prioritize`](skills/prioritize/SKILL.md) | Decide what to work on next across your GitHub repos. | Sonnet | 🟢 Usable |
| [`kickoff`](skills/kickoff/SKILL.md) | Pick the one thing to start with in the repo you just entered. | Opus | 🟢 Usable |
| [`merge-bumps`](skills/merge-bumps/SKILL.md) | Clear the Renovate and Dependabot PRs that are actually safe to merge. | Sonnet | 🧪 Experimental |
| [`verify-bump`](skills/verify-bump/SKILL.md) | Land a dependency bump that green CI alone doesn't prove safe. | Opus | 🟢 Usable |
| [`groom`](skills/groom/SKILL.md) | Clear the dead and duplicated issues out of one repo's backlog. | Opus | 🟢 Usable |
| [`scope-milestone`](skills/scope-milestone/SKILL.md) | Say what the next milestone promises, and which issues it needs. | Opus | 🟢 Usable |
| [`review-branch`](skills/review-branch/SKILL.md) | Have a fresh Claude, Kimi and GPT look for bugs in finished work before it lands. | Opus | 🚧 WIP |
| [`cut-release`](skills/cut-release/SKILL.md) | Decide whether a release is due and which version, then ship it and check what arrived. | Opus | 🧪 Experimental |
| [`file-issue`](skills/file-issue/SKILL.md) | File an issue someone could start cold, or refine a rough one to that bar. | Opus | 🟢 Usable |
| [`audit-standards`](skills/audit-standards/SKILL.md) | File issues where a repo, its code included, falls short of the standards. | Opus | 🟢 Usable |

### Repo setup & toolchain

| Skill | Summary | Suggested model | Maturity |
| --- | --- | --- | --- |
| [`add-devcontainer`](skills/add-devcontainer/SKILL.md) | Pin a repo's toolchain in a devcontainer and make CI take its versions from it. | Opus | 🧪 Experimental |
| [`add-dependency-updates`](skills/add-dependency-updates/SKILL.md) | Set up Renovate and Dependabot in a repo so bumps arrive in mergeable batches. | Sonnet | 🧪 Experimental |
| [`upgrade-toolchain`](skills/upgrade-toolchain/SKILL.md) | Move a pinned toolchain version across every place a repo pins it. | Sonnet | 🧪 Experimental |

`add-devcontainer` and `add-dependency-updates` run only when typed as `/add-devcontainer` and `/add-dependency-updates`: asking for a devcontainer in prose does not start them.

### Skill lifecycle

| Skill | Summary | Suggested model | Maturity |
| --- | --- | --- | --- |
| [`author-skill`](skills/author-skill/SKILL.md) | Capture a session's workflow as a new skill, or refine an existing one. | Opus or Fable | 🟢 Usable |
| [`skill-retro`](skills/skill-retro/SKILL.md) | Improve a skill right after running it, from observed friction. | Opus | 🟢 Usable |
| [`skill-compact`](skills/skill-compact/SKILL.md) | Shrink a skill that has accreted more rules than it needs. | Opus | 🧪 Experimental |
| [`instructions-retro`](skills/instructions-retro/SKILL.md) | Check whether `CLAUDE.md` and friends helped or misled a run without a skill. | Opus | 🟢 Usable |

### Session helpers

| Skill | Summary | Suggested model | Maturity |
| --- | --- | --- | --- |
| [`pick-model`](skills/pick-model/SKILL.md) | Pick the cheapest Claude model that still fits the task. | Sonnet | 🟢 Usable |
| [`claude-md-compact`](skills/claude-md-compact/SKILL.md) | Shrink `CLAUDE.md` when global preferences have accreted. | Opus | 🟢 Usable |

Maturity: 🚧 WIP → 🧪 Experimental → 🟢 Usable → 🛡️ Battle-tested — judged
from each skill's history log by `/skill-retro`; the promotion bars live in
[`tools/skill-refiner`](tools/skill-refiner/Maturity.fs).

"Suggested model" is the model to *run* a skill with. Writing or refining a
skill is different — switch to the most capable model first; the threshold and
rationale live in
[references/skill-conventions.md](references/skill-conventions.md).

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
    [`repo-settings.sh --all`](skills/audit-standards/scripts/repo-settings.sh)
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

## Setup

```sh
git clone --recurse-submodules https://github.com/NicoVIII/claude-config.git ~/.claude
```

`standards/` is a submodule, so a clone without that flag leaves `CLAUDE.md`
naming files that are not there; `git submodule update --init` fetches them
afterwards.

If `~/.claude` already exists:

```sh
cd ~/.claude
git init -b main
git remote add origin https://github.com/NicoVIII/claude-config.git
git pull origin main
git branch --set-upstream-to=origin/main main
git submodule update --init
```

`git pull` refuses to overwrite untracked files, so move an existing
`CLAUDE.md`, `README.md`, or `skills/` aside first and merge back what you want
to keep.

To update, pull with `git pull --recurse-submodules`. A plain `git pull` leaves
`standards/` on the old commit, showing as modified, until `git submodule update`
checks out the new one.

## After cloning

- Install what the skills shell out to: [`gh`](https://cli.github.com/),
  authenticated (`prioritize`, `merge-bumps` and `verify-bump` are built on
  it), the [.NET SDK](https://dotnet.microsoft.com/download) 10 or newer
  (`prioritize`'s gather step, `merge-bumps`'s survey step,
  `audit-standards`' settings check and the shared `tools/skill-refiner` are F#
  programs — the last makes it a prerequisite of the skill-authoring workflow,
  not just of one skill), and `rg` (ripgrep).
- For repos with a devcontainer, install Docker, [mise](https://mise.jdx.dev)
  and [Node.js](https://nodejs.org) 22.12 or newer. mise installs the
  [devcontainer CLI](https://github.com/devcontainers/cli) at a pinned version
  on first use, and does not have to be activated in your shell; the CLI itself
  runs on Node.js. To call it yourself, use `tools/in-devcontainer.sh --cli`. Keep mise up to date, since it regularly gets security
  fixes. `CLAUDE.md` has Claude Code run on the host and send builds, tests and
  the like into the container through
  [`tools/in-devcontainer.sh`](tools/in-devcontainer/Program.fs). It creates the
  container if there is none, and refuses one older than its configuration
  until you agree to `in-devcontainer.sh --recreate`. The container is not a
  strict sandbox: it can write to the repository, git hooks included.
- Add your `settings.json` manually — it is gitignored and not tracked, because
  it holds machine preferences (`theme`, `tui`, `effortLevel`) that the
  `/config` menu rewrites. The permission allowlist is the one part worth
  versioning, so it lives in `permissions.json`; `just sync-permissions` copies
  it in, replacing whatever `.permissions` is there. Without
  [`just`](https://just.systems) and `jq` on the host, run it from `~/.claude`
  as `tools/in-devcontainer.sh just sync-permissions`. Re-run it after editing.
- Use `settings.local.json` for secrets and machine-specific overrides (also gitignored).
- Run `git config --global push.recurseSubmodules check` on the host, so a push
  of `~/.claude` (or any repo with a submodule) refuses while the pin points at
  a submodule commit not on its remote — such a pin breaks every clone. A dev
  container picks it up from the host's `~/.gitconfig` when it is created.
- If you are not me: `CLAUDE.md` holds *my* personal preferences and loads
  into every Claude Code session — review it and replace what isn't yours.
- To change the config itself — its helpers, checks or tests — read
  [CONTRIBUTING.md](CONTRIBUTING.md).

## Contents

- `CLAUDE.md` — global personal preferences, loaded into every Claude Code session; applies automatically after cloning
- `.claude/CLAUDE.md` — guardrails for working on this repo; loads in sessions started here and in no other project
- `references/` — conventions the skills need wherever they run; nothing auto-loads them, so the skills that need one point at it by path
- `standards/` — how I do a kind of work wherever it comes up, one file per condition; `CLAUDE.md` names when each is read. A submodule: the files live in [NicoVIII/standards](https://github.com/NicoVIII/standards), whose README says how they are written and how a project takes them in without this config
- `skills/` — slash-command skills for Claude Code, see the table above; each
  follows the [Agent Skills](https://agentskills.io/specification) layout, so a
  skill folder — `SKILL.md` plus its `scripts/` — is portable to any agent that
  reads the standard, except where an F# helper reaches out to `tools/` or `lib/`;
  the `HISTORY.md` beside it is this config's own addition, see
  [The history log](docs/design.md#the-history-log)
- `tools/` — runnable helpers shared by several skills, rather than owned by one,
  and so belonging to no skill folder
- `lib/` — the same, minus an entry point: code the helpers reference but
  nobody runs directly
- `docs/` — design rationale for people; no skill or agent reads it

## Design

Two ideas drive the structure: **context is billed**, so each fact lives at the
least-loaded level that still reaches its reader, and **skills are maintained
like code**, so every run leaves evidence in a `HISTORY.md` that drives edits
and measures growth. A third goal is about the repositories the config works
on: **an agent uses the same devcontainer a human contributor does.**
[docs/design.md](docs/design.md) has the reasoning, the diagrams and the log
format.
