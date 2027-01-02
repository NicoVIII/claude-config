---
name: verify-bump
description: Verify and land a single dependency-bump PR in the current repo, from any bump author — Dependabot, Renovate, or human. Use when I ask to verify a bump or dependency-update PR, check whether a version bump is safe to land, or follow up on a PR merge-bumps flagged as major or unverified.
---

Verify one dependency-bump PR, then land it with my confirmation. The goal is landing the bump — a verification that ends in "flagged, again" has failed at its job.

Scope: a single PR in the current repo whose diff is "a dependency changed version" — any author. `merge-bumps` sweeps a repo's bot PRs in bulk and flags the risky ones; this skill is the deep follow-up on one PR.

## Gather

Reuse the *static* findings a same-session `merge-bumps` report established (use sites, workflow reading, changelog links) instead of re-deriving them — but never skip the PR-state query: a rebase since the sweep can change the bump itself (even major→patch), invalidating the report's risk assessment.

- PR state: `gh pr view <n> --json title,headRefName,headRefOid,baseRefName,mergeStateStatus,statusCheckRollup,isDraft` — leave `body` out; a bot's body embeds whole changelogs, ~15k characters in Dependabot's case, and you need a few lines of it. `mergeStateStatus` is computed lazily and often reads `UNKNOWN` on the first query — re-query `gh pr view <n> --json mergeStateStatus,mergeable` before acting on it.
- Every bumped package: for grouped PRs pull just those lines — `gh pr view <n> --json body -q .body | grep -E '^(Update[sd]|Bumps) '` for Dependabot, `… | sed -n '/^This PR contains/,/^---/p'` for Renovate, which lists them in a table — not the whole body, and not just the title. Use the same targeted grep for bot notes that change the plan: `grep -i rebas` surfaces "automatic rebases have been disabled on this pull request" and Renovate's rebase checkbox.
- Situations to surface before verifying (they change the plan, not necessarily abort it):
  - **CI red** → read the failure first — `gh run view <run-id> --log-failed | grep -nEi -B20 'error|failed|exit code'`; unfiltered it returns the entire job, ~300 lines of runner boilerplate around the few that matter. The leading context is not optional: a tool prints its diagnostic and *then* exits, so the line that matches is the runner's exit and the reason sits above it. Trailing runner cleanup rules out `tail` as the shortcut. The verification plan then includes fixing it, not just observing it.
  - **`mergeStateStatus` DIRTY/CONFLICTING** → integrate the base branch yourself in the worktree (see Verify); never wait for the bot's own rebase, `@dependabot rebase` or Renovate's checkbox. It only re-resolves the bump it owns, and both bots leave a branch alone once someone else has pushed to it, Dependabot also once the PR is 30 days old. Stop and hand back only when the conflict is in hand-written source you'd be guessing at.
  - **A lockfile refresh** (Renovate's "Lock file maintenance", or a Dependabot PR touching `devcontainer-lock.json`) → no bot waited before proposing these versions. List every version the diff brings in and find each one's release date in its registry, or for a devcontainer feature in its source repository: `gh api 'repos/<owner>/<repo>/commits?path=src/<feature>/devcontainer-feature.json' --jq '.[].commit.committer.date'` gives the commits that could have set the version. Publishing came after them, so a young commit proves a version too young, but an old one does not prove it old enough: for that, date the run of the repository's release workflow that published it (`gh run list -R <owner>/<repo>`). It lands only once all are 7 days old; a version you cannot date is a question for me, never a pass.
  - **A widened version range** → check in the diff that the lockfile moved to a version only the new range allows. Otherwise CI tested the old one: move the lockfile in the worktree with the package manager and verify that.
  - **Checks pending** → verification can proceed, but landing must wait for green; say so in the verdict.
- Use sites per package: `rg -i <package>` — imports, config files, build scripts.
- What CI actually verifies: read `.github/workflows/*.{yml,yaml}`.
- Breaking changes: open the changelog/release notes linked from the PR body, list the breaking items across the crossed versions, and map each against the use sites.

## Plan the checks

Green CI proves compile + suite pass. Design checks for the gap — match each bump to its risk shape (grouped PRs can hit several; cover at least the worst member's):

- **The bump is a tool that runs other things** (test runner, build orchestration, formatter, CI action): run the orchestration end-to-end locally and confirm outputs and exit codes still integrate with whatever invokes it — a subtly broken runner config can pass trivially while exercising nothing. Cheap counter-check: break one test temporarily and confirm the failure still propagates as a nonzero exit.
- **The bump is a compiler or code generator**: build in the base worktree first and keep the generated output, rebuild on the PR branch, diff the two — a codegen regression that still compiles and passes is exactly what CI misses. Judge the diff: version-stamp noise is fine, behavioral changes need reading.
- **The bump is a test library with custom extension points** (generators/Arb instances, reporters, fixtures): confirm the extensions still compile *and still behave* — property-test generators can silently produce degenerate inputs post-bump while the suite stays green; sample generated values if the API allows.
- **Ordinary library**: exercise the use sites beyond the suite — run the code paths that touch them, walk the changelog's breaking list item-by-item against each use site.

## Verify

Never touch my working tree — verify in a temporary worktree:

```sh
git fetch origin pull/<n>/head:verify-bump-<n>
git worktree add <main checkout>/.claude/worktrees/verify-bump-<n> verify-bump-<n>
```

For baseline comparisons, add a second worktree at the tip of the PR's base branch (usually `origin/main`), and in the PR worktree rebase onto the base branch first (`git rebase origin/<base>`). Rebase rather than merge: it keeps the bump author's commit intact and leaves the branch pushable as the PR's own history. Conflicts in a generated lockfile are not a reason to stop — restore the base copy (`git checkout origin/<base> -- <lockfile>`) and let the package manager regenerate it. Run the planned checks and capture actual output, not impressions. Redirect rather than pipe, so the exit code is the command's own: `cmd > <scratchpad>/step.log 2>&1; echo $?`, then grep or tail the file — after a pipe `$?` is the tail's status, and a pipe-status array isn't portable across shells. Clean up after the verdict (and after any merge):

```sh
git worktree remove --force <path> && git branch -D verify-bump-<n>
```

## Judge & land

Present a verdict with evidence: what ran, what it showed, and every judgment call stated rather than smoothed over ("the codegen diff has 3 changes; they look benign because …"). Then:

- **Clean pass** → ask once to land, naming the method my CLAUDE.md's landing rule picks. If you resolved a conflict, regenerated a file or added a fix, or the PR is `BEHIND`, that confirmation also covers **Push & land**; otherwise land the head you fetched: `gh pr merge <n> --squash --delete-branch --match-head-commit <headRefOid>` (or `--merge`), so a branch the bot updated since is not landed unverified.
- **Failure or needed code changes** → report what failed and which use sites and changelog items are implicated, then propose an *investigation* rather than a finished fix: name what you still have to determine and the checks that would settle it. Wait for my go-ahead before the deep dive — what a fix needs is usually only knowable once the new version is installed, so building it *is* the investigation, and I want to see that coming rather than meet it finished. Then report what you ran and what it showed. A second confirmation gates **Push & land** — never the investigating — and asks the merge method in that same question.

**Push & land** (a branch that needs the push): the local branch name is not the PR's, so spell the refspec out: `git push --force-with-lease=<headRefName>:<headRefOid> origin verify-bump-<n>:<headRefName>` (both from the Gather query) — the rebase rewrote history, and the lease pinned to the SHA you fetched refuses the push if anything landed on the branch meanwhile. If the lease rejects the push, the bump author moved the branch meanwhile: fetch the new head, diff it against your worktree, and re-run the checks on that head; if equivalent, drop your rebase and land that head with `--match-head-commit` set to it. If branch protection or a fork you can't write to rejects the push instead, say so and propose a superseding branch. After the push, `gh pr checks <n> --watch`, then merge with `--match-head-commit <pushed-sha>` so a branch that changed after green isn't landed unverified.

Anything written to GitHub (comments) ends with `🤖 Written by code assistant` on its own line; merges and pushed commits carry their own authorship and need no marker.
