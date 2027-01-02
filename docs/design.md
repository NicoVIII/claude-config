# Design

Why this config is laid out the way it is. Nothing here is needed to use the
skills; [skills/README.md](../skills/README.md) covers that.

Two ideas drive the structure. First, **context is billed**: anything that
auto-loads — `CLAUDE.md`, every skill's frontmatter `description` — costs
tokens in every session, so each fact lives at the least-loaded level that
still reaches its reader. Trigger phrases go in the description, procedure in
the SKILL.md body, shared conventions in `references/` files read by path,
preferences that hold only for one kind of work in `standards/` files that
`CLAUDE.md` names by that work, rules for repositories that aren't mine in a
reference it names, and fixed pipelines into compiled helpers,
because prose that makes a model reproduce a pipeline reloads every run and
regresses where a program doesn't.

```mermaid
flowchart LR
    subgraph always ["in context every session, every project"]
        CM["CLAUDE.md"]
        DESC["skill descriptions (frontmatter)"]
    end
    subgraph invoked ["loaded when a skill is invoked"]
        BODY["SKILL.md body"]
    end
    subgraph demand ["read or run only when pointed at"]
        REF["references/*.md"]
        STD["standards/*.md"]
        TOOLS["tools/, lib/ and per-skill helpers"]
    end
    DESC -->|"trigger phrase matches"| BODY
    BODY -->|"reads by path"| REF
    CM -->|"names the work each is read before"| STD
    CM -->|"names for repositories that aren't mine"| REF
    BODY -->|"shells out to"| TOOLS
```

Second, **skills are maintained like code**: every run leaves evidence, the
evidence drives edits, and growth is measured so accretion has a counter-force.
`/skill-retro` turns a run's observed friction into edits and logs both how the
run went and what the edit did to the skill's `HISTORY.md`; `tools/skill-refiner`
rates maturity from that log and reports growth since the last size anybody
settled on deliberately; `/skill-compact` is the separate pass that
shrinks — separate because removing text in the same pass that fixes friction
is how the friction always wins.

```mermaid
flowchart TD
    AUTHOR["/author-skill<br/>capture a session's workflow"] --> RUN["skill run, in any repo"]
    AUTHOR -->|"log creation: origin baseline"| LOG["HISTORY.md"]
    RUN --> RETRO["/skill-retro<br/>observed friction → skill edits"]
    RETRO -->|"log retro, then log fix"| LOG
    LOG -->|"skill-refiner maturity"| TABLE["maturity table<br/>in skills/README.md"]
    RETRO -->|"skill-refiner ratio past trigger"| COMPACT["/skill-compact<br/>shrink, record new baseline"]
    COMPACT --> LOG
    RETRO --> RUN
```

## One devcontainer for people and agents

The goal: **an agent works on a repository with the same tools a human
contributor has,** and the repository defines them once, in its
`devcontainer.json`. A contributor opens the repository in an editor such as VS
Code, which starts the devcontainer and works inside it. An agent stays on the
host, where it reads and edits the checkout, which is mounted into the
container. Each command that needs the project's tools it sends into the
container, through
[`tools/in-devcontainer.sh`](../tools/in-devcontainer/Program.fs).

```mermaid
flowchart LR
    accTitle: How people and agents reach a repository's devcontainer
    accDescr: A contributor works inside the devcontainer through an editor. An agent runs on the host, edits the checkout directly and sends commands into the same devcontainer through in-devcontainer.sh. The repository's devcontainer.json defines the container, and the checkout is mounted into it.
    HUMAN["contributor"] --> IDE["editor, e.g. VS Code"]
    subgraph host ["host"]
        AGENT["agent, with its skills,<br/>logins and other CLIs"]
        TOOL["in-devcontainer.sh"]
        REPO["checkout, with<br/>devcontainer.json"]
    end
    subgraph container ["devcontainer"]
        TOOLS["compilers, linters, tests,<br/>commit hooks"]
    end
    IDE -->|"works inside"| TOOLS
    AGENT -->|"builds, tests, commits"| TOOL
    TOOL -->|"runs the command in"| TOOLS
    AGENT -->|"reads and edits"| REPO
    REPO -->|"defines, and is mounted into"| container
```

What follows from it:

- **A repository needs nothing special for agents.** The container holds what
  the project needs, and no contributor gets my skills or tools with it.
- **The agent keeps its own setup.** Skills, `CLAUDE.md`, logins and CLIs such
  as `opencode` would otherwise have to be brought into every container, where
  the code of every dependency could reach them.
- **Both can share one container.** The tool finds it by the labels VS Code sets
  too, so it uses the one an editor has already created. Only a worktree needs
  one the tool created itself, because an editor's lacks a mount that git
  relies on there.
- **Wrong tools are refused, not worked around.** When the container is older
  than its configuration, or its setup did not finish, the tool says so and runs
  nothing, and the agent does not fall back to what the host has installed.
- **The host needs little:** what the README lists under
  [After cloning](../README.md#after-cloning), and no project's toolchain
  beyond that.

It is not a strict sandbox. The container can write to the repository, and the
agent itself runs on the host.

## The history log

The `HISTORY.md` beside a `SKILL.md` is that evidence, appended to by the
skills above — and by a run's own executor, when the feedback footer has a run
that met no friction log itself — and by nothing else. One line per event:

```
2026-08-03 · claude-config · 1233 words · fix: failure branch now …
```

— the date, the repo the run happened in, the SKILL.md's size at that moment,
and what happened: `created`, `run`, `retro ok|major`, `fix`, or `compacted`.
Entries from before 2027 grade finer, `retro clean|minor` and `fix small|big`,
and read as `retro ok` and `fix`. Three readers depend on that shape, which is why the file is
written only through `~/.claude/tools/skill-refiner.sh <skill> log …` and never by
hand, and why earlier lines are never rewritten:

- `skill-refiner maturity` rates the skill from the runs since the last
  major retro.
- `skill-refiner ratio` measures growth against the last deliberate size
  (`created` or `compacted`), so the word counts have to be a gap-free series.
- the next `/skill-retro` searches the clauses for a mechanism that already
  failed once, and treats a repeat as evidence against the mechanism rather
  than its wording — hence clauses that name the mechanism, not the symptom.

All three run out of this repo, so a project skill's log needs a clone of it (or
your fork) in `~/.claude` plus the .NET SDK. The log itself commits into the
project repo and travels with the skill; without this config a collaborator can
still read it, but it degrades to a changelog nothing rates. Since nobody there
has read this document, the first entry logged into a project tree seeds a
`.claude/skills/README.md` beside it saying the same thing for that audience —
[`tools/skill-refiner/ProjectSkillsReadme.md`](../tools/skill-refiner/ProjectSkillsReadme.md)
is the text, planted once and never overwritten. It also carries that tree's
maturity table, the counterpart of the one in
[`skills/README.md`](../skills/README.md) and the only place a project
skill's suggested model is recorded. It arrives with headers and no rows: the
rating comes from the log, but the summary and the model do not, so
`skill-refiner maturity` asks for the row rather than inventing one. Seeding
also names the skills already sitting in that tree: the empty table lists none
of them, and nothing else in the loop reaches a skill that is never logged.
