---
name: audit-standards
description: Check the current repository against my standards and file issues for the gaps. Use when I ask whether a repo follows my standards, to audit or check a repo against them, to find where a repo has drifted from them, to check or fix the GitHub settings of all my repos, or after a standard changed and older repos need to catch up.
---

Audit one repository, the one you are in, against the structural standards, and turn the gaps into issues. Read-only until I approve; it fixes nothing. Fixing is ordinary work that starts from `/kickoff`.

## Scope

- **Audited:** `repo-setup.md`, the *Entry points*, *README badges* and *Decision records* sections of `documentation.md`, and the *Labels* section of `github.md`, judged on open issues only. These are what a look at the repo can settle.
- **Not audited:** `code-style.md`, `architecture.md`, `testing.md`, `server-backend.md`, the remaining sections of `documentation.md` and `github.md`. They judge code or prose, and that belongs in reviews. A gap you happen to see there goes on a closing list of proposals, not into an issue.
- **Never a finding:** a rule under a *Not settled* heading, or a rule about how each change is made, such as when a bump may land or that a change adds its changelog line. Looking at the repo can't settle those.
- **A rule under an *experiment* heading is audited like any other.** Applying it is how the experiment gets its evidence. The issue for its gap says the rule is on trial and links the issue named in the heading.

**Only the GitHub settings, of one or all my repos:** run `~/.claude/skills/audit-standards/scripts/repo-settings.sh`, with `--all` for every repo, report the gaps, and stop. The steps below don't apply. `--fix` follows the rule in step 6.

## 1. Which standards, which version

- Where `docs/standards/` exists, audit against it: it is the version the repo conforms to. Empty folder → `git submodule update --init docs/standards` first. Then check how far the pin is behind:
  ```sh
  git -C docs/standards fetch -q origin
  git -C docs/standards rev-list --count HEAD..origin/main
  git -C docs/standards diff --stat HEAD origin/main -- repo-setup.md documentation.md github.md
  ```
  Any change to an audited file makes moving the pin a finding of its own. *(Untested — no submodule-pinned repo audited yet; whether "any change" is too eager is unconfirmed.)*
- Otherwise audit against `~/.claude/standards/`, and say so in the report. Taking the standards in as a submodule is optional, so its absence is not a gap.
- Read every audited file in full before judging anything.

## 2. Declared deviations

Read `AGENTS.md` at the root and in subdirectories, and the root `CLAUDE.md` if one exists. A rule they say this repo does differently is **declared**: never a gap, however the standard reads. Also run `gh issue list --state closed --search "reason:\"not planned\"" --limit 100 --json number,title`. A gap closed there as not planned, with no `AGENTS.md` line for it, is not filed again; it becomes a *record* proposal (step 5).

## 3. Facts

Collect before judging. Each verdict cites one of these, or a path:

```sh
gh repo view --json visibility,defaultBranchRef,latestRelease
git tag --sort=-v:refname | head -3
~/.claude/skills/audit-standards/scripts/repo-settings.sh     # default branch protection, deletion of merged branches, security settings
gh issue list --limit 200 --json number,title,labels -q '.[] | "#\(.number) \(.title) [\([.labels[].name] | join(","))]"'
ls -a; ls .github/workflows .devcontainer docs docs/decisions 2>/dev/null
```

`repo-settings.sh` judges the *Default branch* and *Security* settings and Dependabot security updates itself, so take its gaps over. The `SECURITY.md` rule it leaves to you: a repository without one gets the shared policy. Left to you: declared deviations, whether the required check is the job that runs `just check`, and required approvals (`required_approving_review_count` in `gh api repos/{owner}/{repo}/rules/branches/<default>`). It reads "1.0" from tags like `v1.2.0`, not from per-package tags.

## 4. Judge

Go standard by standard and rule by rule. Settle the condition first: a rule whose condition the repo doesn't meet is *n/a*. Examples: branch protection for a private repo; required pull requests below 1.0; the devcontainer-in-CI job where there is no devcontainer yet. Each rule comes out as one of:

- **conforms**
- **gap**
- **declared**
- **n/a**
- **can't tell**: name what would settle it. Never guess a gap.

Then group the gaps into **concerns**: work someone would do in one go. Adopting the just + lefthook gate is one concern, even though it covers four rules. A concern is one of:

- **trivial**: a repository setting, or a change of a few lines with nothing left to decide. Per `github.md`, it is fixed, not filed.
- **issue**: anything larger.
- **sweep**: gaps too small for an issue of their own but not trivial, bundled into one sweep issue, or added to the open one (`gh issue list --search "sweep in:title"`).

For each issue-sized concern, search the open issues with two or three key terms, then once more with synonyms. When an open issue covers it, the concern becomes *extend #n* where that issue misses part of it, and is dropped where it doesn't.

## 5. Propose

Present everything in one message, grouped. Ask **once per group**:

```
issue (2)
  Pin the toolchain in a devcontainer — none exists; CI installs node by its own version (repo-setup: Toolchain)
  Add CONTRIBUTING.md — setup and checks live in the README (documentation: Entry points)
extend (1)
  #12 Dependabot config — lacks the devcontainer ecosystem (repo-setup: Dependency updates)
trivial (1)
  block force pushes on main — ruleset lacks non_fast_forward (repo-setup: Default branch)
record (1)
  #30 closed not planned, no AGENTS.md line — propose: "No CHANGELOG: releases are notes-only, see #30"
declared (1) · n/a (4) · can't tell (1)
  can't tell: whether CI's versions come from devcontainer.json — the workflow reads a .tool-versions file, unclear which wins
conforms: 14 rules
```

For each line, I may answer *file* (*apply* for a trivial one), *skip*, or *not here*. *Not here* means the repo deliberately differs: draft the `AGENTS.md` line with my reason, so no later run files it again.

## 6. Apply

- **issue / sweep**: for each approved concern, follow `/file-issue`'s *File* steps 3–6, one at a time. The type label is usually `foundation`. The body links the standard and section it closes the gap to, in the version from step 1: for `docs/standards/`, the file at its pinned commit; for `~/.claude/standards/`, its GitHub copy (`https://github.com/NicoVIII/standards/blob/main/<file>#<section>`).
- **extend**: fold the missing part into that issue's body with `gh issue edit <n> --body-file`.
- **trivial**: list them as done-by-hand items, or apply them now if I ask. Never file them. For gaps marked `--fix`, that is `repo-settings.sh --fix`. It changes live settings and knows no declared deviations, so run it only once I have approved every fix it would make; `--all --fix` reaches my private repos too.
- **record / not here**: add the lines to `AGENTS.md` in one commit, landed the way the repo lands work.

Every issue body and comment ends with `🤖 Written by code assistant` on its own line.

Stop when the approved groups are applied. Then list, without acting on them:
- the proposals from outside the audited scope;
- any rule whose wording made a verdict hard to reach. That is feedback for the standard itself.

---

This skill is not yet battle-tested. At the end of the run, say briefly whether any instruction above was ambiguous, wrong, or needed a workaround. If none was and I corrected nothing during the run, log it instead: from the session repo's working directory run `~/.claude/bin/skill-refiner.sh <this skill's name> log run`, then commit the `HISTORY.md` line it names, alone, in the repo that holds the skill. Where that script does not exist, skip the logging.
