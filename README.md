# Claude Code Config

Shared skills and configuration for Claude Code, versioned as `~/.claude`.
Primarily versioning my own setup, but meant to be usable by others —
fork it and make it yours.

## What is in here

| Part | What it does | Where |
| --- | --- | --- |
| **Instructions** | Tell the agent how I want work done, in every session. `CLAUDE.md` always loads and names the standard to read before each kind of work. | [`CLAUDE.md`](CLAUDE.md), [`standards/`](https://github.com/NicoVIII/standards) |
| **Skills** | Workflows you start, such as `/prioritize` or `/file-issue`. Some bring helpers of their own. | [`skills/`](skills/README.md) |
| **Tools** | Command-line programs that instructions and skills call, and that you can run too. | [`tools/`](tools/README.md) |

They are built to work together: `CLAUDE.md` has agents use one of the tools and
start one of the skills by itself, and several skills read the standards.

New here? [Set it up](#setup), replace `CLAUDE.md` with your own preferences, then
see [how the skills work together](skills/README.md#workflows).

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
  runs on Node.js. Keep mise up to date, since it regularly gets security fixes.
  `CLAUDE.md` has Claude Code run on the host and send builds, tests and the like
  into the container through
  [`in-devcontainer.sh`](tools/README.md#in-devcontainersh).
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

## Other folders

- `references/` — conventions the skills need wherever they run, and the rules
  for working in repositories that aren't mine; nothing auto-loads them, so the
  skills, or `CLAUDE.md` for those rules, point at one by path
- `lib/` — what only the helpers themselves use, so nobody runs it directly
- `docs/` — design rationale for people; no skill or agent reads it
- `.claude/` — instructions and permissions for working on this repo; they load
  in sessions started here and in no other project

## Design

Two ideas drive the structure: **context is billed**, so each fact lives at the
least-loaded level that still reaches its reader, and **skills are maintained
like code**, so every run leaves evidence in a `HISTORY.md` that drives edits
and measures growth. A third goal is about the repositories the config works
on: **an agent uses the same devcontainer a human contributor does.**
[docs/design.md](docs/design.md) has the reasoning, the diagrams and the log
format.
