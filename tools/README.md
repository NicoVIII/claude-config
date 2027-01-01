# Tools

Command-line programs that no single skill owns. Agents run them most, but each
works from your own shell too. What they need installed is under
[After cloning](../README.md#after-cloning); an F# tool builds itself on its
first run, and again after its source changes.

| Tool | Use it to | Run by |
| --- | --- | --- |
| [`in-devcontainer.sh`](#in-devcontainersh) | run a command in a repository's devcontainer, from the host | `CLAUDE.md`, and the skills that build or verify a devcontainer |
| [`skill-refiner.sh`](#skill-refinersh) | log what happened to a skill, rate its maturity, measure its growth | the skills under Skill lifecycle, and a skill's feedback footer |
| [`claude-md-growth.sh`](#claude-md-growthsh) | see whether `CLAUDE.md` is due for a compaction | the pre-commit hook, `/claude-md-compact` |

A helper that only one skill uses sits in that skill's `scripts/` folder. One of
those is worth running yourself: [`repo-settings.sh`](#repo-settingssh).

## in-devcontainer.sh

Runs a command with the tools a repository pins in its devcontainer, while you
stay on the host. [One devcontainer for people and agents](../docs/design.md#one-devcontainer-for-people-and-agents)
explains why agents work this way.

```sh
~/.claude/tools/in-devcontainer.sh just check    # run a command in the current directory
~/.claude/tools/in-devcontainer.sh --recreate    # replace the container
~/.claude/tools/in-devcontainer.sh --cli --help  # the pinned devcontainer CLI itself
```

- **The first call in a repository creates its container,** which can take
  minutes. Later calls reuse it, and so does an editor such as VS Code.
- **It refuses a container it cannot trust,** such as one older than its
  configuration or one whose setup did not finish, and says what to do.
- **`--recreate` deletes whatever exists only inside the container** and closes
  editors attached to it. Agents ask first, except for a stopped container.
- **Exit code 125 means the tool itself failed.** Any other code is the
  command's own.
- **A worktree uses the main checkout's container.** It has to lie inside the
  main checkout and have the same devcontainer configuration.
- **An interrupted command keeps running in the container.** Stop it there
  before starting it again.
- **The container is not a strict sandbox:** it can write to the repository, git
  hooks included.

## skill-refiner.sh

Keeps the `HISTORY.md` beside a skill, and reads it. The skill is a name, looked
up in the current repository's `.claude/skills` first and then here, or a path
to its folder.

```sh
~/.claude/tools/skill-refiner.sh groom maturity  # the rating its log supports, and what the next one needs
~/.claude/tools/skill-refiner.sh groom ratio     # how far it has grown since its last deliberate size
~/.claude/tools/skill-refiner.sh groom log run   # append an entry: a run without friction
```

`maturity` and `ratio` change nothing. `log` also takes `creation`, `retro`,
`fix` and `compacted`, which the lifecycle skills write for you. Never edit the
log by hand while the tool runs:
[The history log](../docs/design.md#the-history-log) has the format and what
reads it.

## claude-md-growth.sh

Prints how many words `CLAUDE.md` has gained since it was last compacted, and
whether that is enough to run `/claude-md-compact`. It changes nothing. The
pre-commit hook runs it on every commit that changes `CLAUDE.md`.

```sh
~/.claude/tools/claude-md-growth.sh          # ~/.claude
~/.claude/tools/claude-md-growth.sh <folder> # another checkout of this config
```

## repo-settings.sh

Checks the GitHub settings of your own repositories against
[`standards/repo-setup.md`](https://github.com/NicoVIII/standards/blob/main/repo-setup.md).
It belongs to `/audit-standards`.

```sh
~/.claude/skills/audit-standards/scripts/repo-settings.sh        # the current repository
~/.claude/skills/audit-standards/scripts/repo-settings.sh --all  # all of yours
```

Either form takes `--fix`, which **changes settings on GitHub**: it closes the
gaps with a single right answer and then reports what is left.
