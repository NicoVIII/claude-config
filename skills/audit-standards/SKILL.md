---
name: audit-standards
description: Check the current repository against my standards and file issues for the gaps. Use when I ask whether a repo follows my standards, to audit or check a repo against them, to find where a repo has drifted from them, to check or fix the GitHub settings of all my repos, after a standard changed and older repos need to catch up, or when Dependabot proposes moving the standards submodule.
---

Audit one repository, the one you are in, against the standards, and turn the gaps into issues. Read-only until I approve; it fixes nothing. Fixing is ordinary work that starts from `/kickoff`.

## Scope

- **Audited:** `repo-setup.md`, `language-choice.md`, the *Entry points*, *README badges* and *Decision records* sections of `documentation.md`, and the *Labels* section of `github.md`, judged on open issues only. These are what a look at the repo can settle.
- **Code:** `code-style.md`, `architecture.md`, `testing.md` and `server-backend.md`, by the rules that changed since the pin plus one baseline issue per repo. [`code-pass.md`](code-pass.md) says how.
- **Not audited:** `commit-messages.md`, `library.md`, and the remaining sections of `documentation.md` and `github.md`. A gap you happen to see there goes on a closing list of proposals, not into an issue.
- **Never a finding:** a rule under a *Not settled* heading, or a rule about how each change is made, such as when a bump may land or that a change adds its changelog line. Looking at the repo can't settle those.
- **A rule under an *experiment* heading is audited like any other.** Applying it is how the experiment gets its evidence. The issue for its gap says the rule is on trial and links the issue named in the heading.

**Only the GitHub settings, of one or all my repos:** run `~/.claude/skills/audit-standards/scripts/repo-settings.sh`, with `--all` for every repo, report the gaps, and stop. The steps below don't apply. `--fix` follows the rule in step 6.

## 1. Which standards, which version

- Where `docs/standards/` exists, its pin records the version this repo was last audited against, and only this skill moves it. Audit against the newest version, the one the pin will move to, not the pin itself. Empty folder → `git submodule update --init docs/standards` first. Then:
  ```sh
  git -C docs/standards fetch -q origin
  target=$(git -C docs/standards rev-parse origin/main)
  git -C docs/standards log --oneline HEAD..$target
  git -C docs/standards diff --stat HEAD $target
  git -C docs/standards show $target:repo-setup.md   # likewise each file you read
  ```
  When the log is empty, the pin is current: audit against it, and there is no pin move to propose. Otherwise note which changed files or sections are not audited. The pin move brings them in unchecked, and step 5 names them.
- An open Dependabot pull request bumping `docs/standards` is a reason for this run, not something to merge: the pin move in step 6 supersedes it. *(Untested: no Dependabot pull request for the submodule has been seen yet. Whether Dependabot closes it once the pin has moved past its version is unconfirmed.)*
- Where it doesn't exist, run the same `fetch`, `target` and `show` commands on `~/.claude/standards` and audit against that `$target`: its checkout may be behind or hold a draft. Whether the absence is a gap depends on `gh repo view --json owner,isArchived,languages`: in a repo of mine that is not archived and has a language listed, it is one (repo-setup: Standards), and step 5 proposes adopting it in the *pin* group, not as an issue. In any other repo it is *n/a*. *(Untested: no run has adopted the submodule yet.)*
- Read every audited file in full before judging anything.

## 2. Declared deviations

Read `AGENTS.md` at the root and in subdirectories, and the root `CLAUDE.md` and `.claude/CLAUDE.md` where they exist. A rule they say this repo does differently is **declared**: never a gap, however the standard reads. Also run `gh issue list --state closed --search "reason:\"not planned\"" --limit 100 --json number,title`. A gap closed there as not planned, with no `AGENTS.md` line for it, is not filed again; it becomes a *record* proposal (step 5).

## 3. Facts

Collect before judging. Each verdict cites one of these, or a path:

```sh
gh repo view --json visibility,defaultBranchRef,latestRelease
git tag --sort=-v:refname | head -3
~/.claude/skills/audit-standards/scripts/repo-settings.sh     # default branch protection, deletion of merged branches, description, security settings
gh issue list --limit 200 --json number,title,labels -q '.[] | "#\(.number) \(.title) [\([.labels[].name] | join(","))]"'
ls -a; ls .github/workflows .devcontainer docs docs/decisions 2>/dev/null
```

For `language-choice.md`, also list the scripts and tools beside the project's main code, the language of each, and the toolchains where each runs: the devcontainer's features, or what CI installs on the runner. The main language itself is never a finding.

`repo-settings.sh` judges the *Default branch* and *Security* settings, Dependabot security updates, and whether a *Description* exists and avoids the filler openers, so take its gaps over. The `SECURITY.md` rule it leaves to you: a repository without one gets the shared policy. It also leaves to you whether the description matches the README's opening sentence and whether the website field is set where there is a site: `gh repo view --json description,homepageUrl`. Left to you: declared deviations, and whether the required check is the job that runs `just check`. It reads "1.0" from tags like `v1.2.0`, not from per-package tags.

## 4. Judge

Go standard by standard and rule by rule. Settle the condition first: a rule whose condition the repo doesn't meet is *n/a*. Examples: branch protection for a private repo; required pull requests below 1.0; the devcontainer-in-CI job where there is no devcontainer yet. Each rule comes out as one of:

- **conforms**
- **gap**
- **declared**
- **n/a**
- **can't tell**: name what would settle it. Never guess a gap.

Then do the code pass: read [`code-pass.md`](code-pass.md) and follow it.

Group the gaps into **concerns**: work someone would do in one go. Adopting the just + lefthook gate is one concern, even though it covers four rules. A concern is one of:

- **trivial**: a repository setting, or a change of a few lines with nothing left to decide. Per `github.md`, it is fixed, not filed.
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
  #12 Dependabot config — lacks the devcontainer ecosystem (repo-setup: Dependency updates)
trivial (1)
  block force pushes on main — ruleset lacks non_fast_forward (repo-setup: Default branch)
record (1)
  #30 closed not planned, no AGENTS.md line — propose: "No CHANGELOG: releases are notes-only, see #30"
covered (1)
  #15 no file declares the version (repo-setup: Releases)
pin (1)
  move docs/standards 1ed46f9 → 15efb85, 2 commits; unaudited changes it brings in: library.md; supersedes Dependabot #41
  — or, without a docs/standards: adopt it at 15efb85, with its AGENTS.md list and Dependabot entry
declared (1) · n/a (4) · can't tell (1)
  can't tell: whether CI's versions come from devcontainer.json — the workflow reads a .tool-versions file, unclear which wins
conforms: 14 rules
code: no changed rules checked, the baseline comes first
```

For each line, I may answer *file* (*apply* for a trivial one), *skip*, or *not here*. *Not here* means the repo deliberately differs: draft the `AGENTS.md` line with my reason, so no later run files it again.

## 6. Apply

- **issue / sweep**: for each approved concern, follow `/file-issue`'s *File* steps 3–6, one at a time. The type label is usually `foundation`. The body links the standard and section it closes the gap to, in the version from step 1: for `docs/standards/`, the file at `$target`; without one, its GitHub copy (`https://github.com/NicoVIII/standards/blob/<target>/<file>#<section>`).
- **extend**: fold the missing part into that issue's body with `gh issue edit <n> --body-file`.
- **trivial**: list them as done-by-hand items, or apply them now if I ask. Never file them. For gaps marked `--fix`, that is `repo-settings.sh --fix`. It changes live settings and knows no declared deviations, so run it only once I have approved every fix it would make; `--all --fix` reaches my private repos too.
- **record / not here**: add the lines to `AGENTS.md` in one commit, landed the way the repo lands work.
- **pin**: run this last, after the issues are filed. Run `git -C docs/standards checkout -q $target` and commit `docs/standards` on its own, landed the way the repo lands work. The subject is `standards: audited against <short sha>`. The body lists the issues this run filed or extended, and the unaudited files the move brings in. That keeps `git log -- docs/standards` a record of the audits. Close the superseded Dependabot pull request with a comment naming that commit. To adopt instead of move: `git submodule add https://github.com/NicoVIII/standards.git docs/standards`, check out `$target` there, add the list of applicable standards to `AGENTS.md` as the standards README describes under *Using them in a repository*, and add the `gitsubmodule` ecosystem to the Dependabot config if there is one. All of it goes into that one commit. If I skip the pin move, the pin stays where it is, but the filed issues still cite `$target`.

Every issue body and comment ends with `🤖 Written by code assistant` on its own line.

Stop when the approved groups are applied. Then list, without acting on them:
- the proposals from outside the audited scope;
- any rule whose wording made a verdict hard to reach. That is feedback for the standard itself.
