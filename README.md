# Claude Code Config

Shared skills and configuration for Claude Code, versioned as `~/.claude`.
Primarily versioning my own setup, but meant to be usable by others —
fork it and make it yours.

## Skills

[skills/README.md](skills/README.md) lists the skills, the model to run each
with, and the order they are meant to run in.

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
- `lib/` — what only the helpers themselves use, so nobody runs it directly
- `docs/` — design rationale for people; no skill or agent reads it

## Design

Two ideas drive the structure: **context is billed**, so each fact lives at the
least-loaded level that still reaches its reader, and **skills are maintained
like code**, so every run leaves evidence in a `HISTORY.md` that drives edits
and measures growth. A third goal is about the repositories the config works
on: **an agent uses the same devcontainer a human contributor does.**
[docs/design.md](docs/design.md) has the reasoning, the diagrams and the log
format.
