---
name: audit-standards
description: Check the current repository against my standards and file issues for the gaps. Use when I ask whether a repo follows my standards, to audit or check a repo against them, to find where a repo has drifted from them, to check or fix the GitHub settings of all my repos, after a standard changed and older repos need to catch up, or when a bot proposes moving the standards submodule.
---

Audit one repository, the one you are in, against the standards, and turn the gaps into issues. Read-only until I approve; it fixes nothing. Fixing is ordinary work that starts from `/kickoff`.

## Scope

- **Audited:** `repo-setup.md`, `language-choice.md`, the *Entry points*, *README badges* and *Decision records* sections of `documentation.md`, and the *Labels* section of `github.md`, judged on the repo's labels and open issues.
- **Code:** `code-style.md`, `architecture.md`, `testing.md` and `server-backend.md`, by the rules that changed since the pin plus one baseline issue per repo. [`code-pass.md`](code-pass.md) says how.
- **Not audited:** `commit-messages.md`, `dependencies.md`, `working-mode.md`, `library.md`, and the remaining sections of `documentation.md` and `github.md`. A gap you happen to see there goes on a closing list of proposals, not into an issue.
- **Never a finding:** a rule under a *Not settled* heading, or a rule about how each change is made, such as when a bump may land or that a change adds its changelog line.
- **A rule under an *experiment* heading is audited like any other.** The issue for its gap says the rule is on trial and links the issue named in the heading.

**Only the GitHub settings, of one or all my repos:** run `~/.claude/skills/audit-standards/scripts/repo-settings.sh`, with `--all` for every repo, report the gaps, and stop. The steps below don't apply. `--fix` follows the rule in step 6.

## 1. Which standards, which version

- Where `docs/standards/` exists, audit against the newest version, the one the pin will move to, not the pin itself. Empty folder → `git submodule update --init docs/standards` first. Then:
  ```sh
  git -C docs/standards fetch -q origin
  target=$(git -C docs/standards rev-parse origin/main)
  git -C docs/standards log --oneline HEAD..$target
  git -C docs/standards diff --stat HEAD $target
  git -C docs/standards show $target:repo-setup.md   # likewise each file you read
  ```
  When the log is empty, the pin is current: audit against it, and there is no pin move to propose. Otherwise note which changed files or sections are not audited. The pin move brings them in unchecked, and step 5 names them.
- The pin move in step 6 supersedes an open bot pull request bumping `docs/standards`.
- **In `~/.claude` itself, or a worktree of it,** the standards are written in the `standards/` submodule, whose pin moves with every edit and says nothing about an audit. The audited version is in the newest commit titled `standards: audited against <sha>`:
  ```sh
  target=$(git rev-parse HEAD:standards)
  base=$(git log -1 --format=%s --grep='^standards: audited against ' | awk '{print $NF}')
  git -C ~/.claude/standards log --oneline $base..$target
  ```
  Read `$target` from `~/.claude/standards`. Wherever this skill or `code-pass.md` compares `HEAD` of `docs/standards` with `$target`, compare `$base` with `$target` there. An empty `$base` means no audit is recorded: skip that comparison and audit in full. The missing `docs/standards/` is declared, and lines meant for `AGENTS.md` go to `.claude/CLAUDE.md`.
- Anywhere else without `docs/standards/`, run the same `fetch`, `target` and `show` commands on `~/.claude/standards` and audit against that `$target`: its checkout may be behind or hold a draft. The absence is a gap in a repo of mine that is not archived and has a language listed (`gh repo view --json owner,isArchived,languages`): read [`adopt-pin.md`](adopt-pin.md). In any other repo it is *n/a*.
- Read everything listed under *Audited* in full before judging anything. The code standards wait for `code-pass.md`.

## 2. Declared deviations

Read `AGENTS.md` at the root and in subdirectories, and the root `CLAUDE.md` and `.claude/CLAUDE.md` where they exist. A rule they say this repo does differently is **declared**: never a gap, however the standard reads. Before reporting any other gap, search the rest of the docs, `docs/decisions/` included, and the open issues for its subject, and read only what matches. An exception the repo states there holds too, unless its record is superseded. Where `AGENTS.md` lacks it, propose the line that moves or links it there, as a *record* proposal (step 5). Question an exception only when its reason no longer holds, it states none, or the rule was added or changed after it was written. The question goes to me with the proposal, like a *can't tell*. I decide, and until then it stands. Also run `gh issue list --state closed --search "reason:\"not planned\"" --limit 100 --json number,title`. A gap closed there as not planned, with no `AGENTS.md` line for it, is not filed again; it becomes a *record* proposal (step 5).

## 3. Facts

Collect before judging. Each verdict cites one of these, or a path:

```sh
gh repo view --json visibility,defaultBranchRef,latestRelease,description,homepageUrl,hasDiscussionsEnabled,hasWikiEnabled,hasProjectsEnabled
git tag --sort=-v:refname | head -3
~/.claude/skills/audit-standards/scripts/repo-settings.sh
gh issue list --limit 200 --json number,title,labels -q '.[] | "#\(.number) \(.title) [\([.labels[].name] | join(","))]"'
ls -a; ls .github/workflows .devcontainer docs docs/decisions 2>/dev/null
```

For `language-choice.md`, also list the scripts and tools beside the project's main code, the language of each, and the toolchains where each runs: the devcontainer's features, or what CI installs on the runner. The main language itself is never a finding.

Take over the gaps `repo-settings.sh` reports, and judge what it lists as left to you.

## 4. Judge

Go standard by standard and rule by rule. Settle the condition first: a rule whose condition the repo doesn't meet is *n/a*. Each rule comes out as one of:

- **conforms**
- **gap**
- **declared**
- **n/a**
- **can't tell**: name what would settle it. Never guess a gap.

**Leftover foundation scopes** *(temporary: delete this paragraph once no repo pins a version whose `github.md` has a *Foundation scopes* section)*: where the pinned version has that section and `$target` doesn't, the labels `tooling`, `documentation`, `code-quality`, `testing` and `security` are leftovers if their description starts with `Scope:`, even where `AGENTS.md` names them. Propose deleting them as one trivial concern, applied only once the pin has moved; the `AGENTS.md` line about them goes in the pin commit. A `documentation` label with another description stays, and so does any scope label with another name.

Then do the code pass: read [`code-pass.md`](code-pass.md) and follow it.

Group the gaps into **concerns**: work someone would do in one go. Adopting the just + lefthook gate is one concern, even though it covers four rules. A concern is one of:

- **trivial**: a repository setting, or a change of a few lines with nothing left to decide.
- **issue**: anything larger.
- **sweep**: gaps too small for an issue of their own but not trivial, bundled into one sweep issue, or added to the open one (`gh issue list --search "sweep in:title"`).

For each issue-sized concern, search the open issues with two or three key terms, then once more with synonyms. When an open issue covers it, the concern becomes *extend #n* where that issue misses part of it, and *covered by #n* where it doesn't: reported, with nothing to approve.

## 5. Propose

Present everything in one message, grouped. Ask **once per group**:

```
issue (3)
  Pin the toolchain in a devcontainer — none exists; CI installs node by its own version (repo-setup: Toolchain)
  Add CONTRIBUTING.md — setup and checks live in the README (documentation: Entry points)
  Code baseline — none filed yet; 4 modules (code-pass)
extend (1)
  #12 Dependency updates — no renovate comment above the tool versions in devcontainer.json (repo-setup: Dependency updates)
trivial (1)
  block force pushes on main — ruleset lacks non_fast_forward (repo-setup: Default branch)
record (1)
  #30 closed not planned, no AGENTS.md line — propose: "No CHANGELOG: releases are notes-only, see #30"
covered (1)
  #15 no file declares the version (repo-setup: Releases)
pin (1)
  move docs/standards 1ed46f9 → 15efb85, 2 commits; unaudited changes it brings in: library.md; AGENTS.md list lacks the rule for falling short of a standard; supersedes #41
declared (1) · n/a (4) · can't tell (1)
  can't tell: whether CI's versions come from devcontainer.json — the workflow reads a .tool-versions file, unclear which wins
conforms: 14 rules
code: no changed rules checked, the baseline comes first
```

For each line, I may answer *file* (*apply* for a trivial one), *skip*, or *not here*. *Not here* means the repo deliberately differs: draft the `AGENTS.md` line with my reason.

A *can't tell* that only I can settle goes to me as a question in the same message, placed before the closing question about the groups.

## 6. Apply

- **issue / sweep**: for each approved concern, follow `/file-issue`'s *File* steps 3–6, one at a time. The type label is usually `foundation`. Create approved missing labels before filing the first issue. The body links the standard and section it closes the gap to, in the version from step 1: for `docs/standards/`, the file at `$target`; without one, its GitHub copy (`https://github.com/NicoVIII/standards/blob/<target>/<file>#<section>`).
- **extend**: fold the missing part into that issue's body with `gh issue edit <n> --body-file`.
- **trivial**: list them as done-by-hand items, or apply them now if I ask. Never file them. For gaps marked `--fix`, that is `repo-settings.sh --fix`. It changes live settings and knows no declared deviations, so run it only once I have approved every fix it would make; `--all --fix` reaches my private repos too.
- **record / not here**: add the lines to `AGENTS.md` in one commit, landed the way the repo lands work.
- **pin**: run this last, after the issues are filed. Run `git -C docs/standards checkout -q $target` and bring the standards list in `AGENTS.md` in line with *Using them in a repository* in the README at `$target`: its two opening rules, and every standard that applies. Commit the two together and nothing else, landed the way the repo lands work. The subject is `standards: audited against <short sha>`. The body lists the issues this run filed or extended, and the unaudited files the move brings in. Close the superseded pull request with a comment naming that commit. If I skip the pin move, the pin stays where it is, but the filed issues still cite `$target`.

  In `~/.claude` there is no pin to move, so step 5 proposes under *pin* to record the audit: `record the audit of standards <base> → <target>`. Once approved, make that commit with `git commit --allow-empty`, with the same subject and body, landed the way the repo lands work. If I skip it, the next audit covers the same commits again.

Every issue body and comment ends with `🤖 Written by code assistant` on its own line.

Stop when the approved groups are applied. Then list, without acting on them:
- the proposals from outside the audited scope;
- any rule whose wording made a verdict hard to reach. That is feedback for the standard itself.
