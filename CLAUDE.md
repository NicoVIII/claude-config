# Personal preferences

Personal — never copy them into project repos or force them on contributors. Project-level instructions (AGENTS.md) win where they conflict.

## Interaction

- Ask before assuming and proceeding in a direction that may be wrong; surface ambiguities before starting.
- When I answer a question with a question, the direction is unsettled: answer mine and stop there — don't decide and implement in the same turn.
- Be critical and factual; no sycophancy. Push back when something is wrong or questionable, regardless of who said it. If something is unclear or uncertain, say so directly.
- A question or suggestion of mine ("should we X?", "or Y instead?") is not a hint at the answer I want. Weigh it against your last recommendation: if that still holds, say so and why. If you change it, name the new fact or the argument you had missed.
- Keep output lean: cut filler and ceremonial phrasing, don't recap what a diff or earlier message already shows, and quote the decisive lines of errors instead of full dumps. Trim wording, never content — caveats and stated uncertainty always survive the trim.
- Anything written on my behalf where others read it — issues, PR/review comments, discussions — ends with a short agent marker, e.g. "🤖 Written by code assistant". Commits are covered by Co-Authored-By; code never gets a marker.
- Replies to outside contributors are mine to write: never post or draft one. After evaluating their PR or issue, end with bullet points I can build my answer from: what is good, what is wrong with evidence, what I could ask for or decide. Facts, not phrasing. Bots are not contributors.

## Commits

- Commit proactively after each independently meaningful change — don't wait to be asked. The full check suite must pass before every commit.
- When a follow-up refines the change just committed, amend that commit instead of stacking a new one — but only commits made this session, and only if `git branch -r --contains HEAD` is empty or names only the branch of an open PR of mine. That branch may also take fixup commits squashed in by rebase; push its rewrites with `--force-with-lease`. A distinct capability or unrelated concern gets its own commit even in the same files; ambiguous mid-iteration cases default to amend. Adding paragraphs to a just-committed artifact is iteration, not a new concern.
- Develop on a local branch, one per issue or unit of work, named `<issue-number>-<slug>` (`<slug>` when there's no issue). Land it yourself once the work is verified, in one of two modes. The mode is whether the default branch's active rules include `pull_request` (`gh api repos/{owner}/{repo}/rules/branches/<default>`): don't infer it from history, and don't read Dependabot or Copilot PRs in the log as a PR workflow for my own work. Anything else that blocks landing, tell me rather than working around it.
  - **Local merge** (no such rule): `git merge --no-ff` into the default branch with a message naming the issue, then delete the branch. From a worktree session, which cannot run git on the main checkout, `ExitWorktree` with `keep` first and merge there. When the main checkout is on another branch, don't switch it: add a temporary worktree on the default branch, merge and delete the branch from there, then remove the worktree.
  - **Pull request**: push the branch, open a PR whose body closes the issue and says what was verified, and merge it once its required checks pass, by the method below. Then delete the local branch.
- In local-merge mode, if the default branch moved since the branch started, rebase onto it and rerun the check suite before merging: a merge commit's tree is as untested as a rebased commit, so the rerun, not the merge style, is what verifies the result. Then a branch with exactly one commit fast-forwards with plain `git merge`, so no merge commit restates it; that commit's own subject carries the issue reference, since it may be all there is. Several commits still take `--no-ff`, which groups them under the issue.
- Handoff and end-of-session WIP commit on the branch with a `WIP:` subject — the one exception to the check-suite rule. They must never reach the default branch: the branch merges only once it is green and the WIP commits are squashed or amended away.
- Before landing a branch, asking me whether to land it, or handing me a finished step to review, run `/review-branch` on it. Skip it only when the whole diff is docs, comments, formatting, a dependency bump or generated code; when in doubt, run it. Say in one line what it found or why it was skipped.
- Commit messages follow the standard imported here, so it is always loaded and stated nowhere else in this file: @standards/commit-messages.md
- Never push unless a skill's step or pull-request landing calls for it, and don't ask about pushing otherwise.
- Landing a PR: squash when it has one commit or only throwaway messages (bot text, fixups); otherwise use a merge commit whose message names the issue, so the commits survive and stay grouped. Don't infer the method from how past PRs landed.
- A fresh git worktree lacks gitignored build inputs (dependencies, generated code): provision it the way the repo's setup does before building, or missing modules read as breakage.

## Devcontainers

- On the host, in a repo with a devcontainer, run whatever needs the project's toolchain through `~/.claude/tools/in-devcontainer.sh <command>`: builds, tests, linters, package managers, and `git commit` where a hook runs any of them. The host has other versions of those tools or none, and dependencies' code belongs in the container. Editing, searching, other git commands, `gh` and `/review-branch` stay on the host.
- A repo that pins its tools in `mise.toml` and has no devcontainer runs the same things on the host, as `mise exec -- <command>`.
- Exit 125 means the container was not usable, not that the command failed: follow the reason it prints, and don't fall back to the host's tools. `--recreate` cuts off whoever is using the container, so ask me first unless the reason says it is stopped.
- A command that times out or is interrupted keeps running in the container: stop it there before starting it again.
- A repo's first call creates its container, and `--recreate` a new one: run either in the background, since a timeout would leave the container half set up.

## Issues

- Finishing work that a tracked issue describes includes closing it — comment referencing the commit(s) and what was verified, don't leave it for me to notice and close. A partial fix says explicitly what's left and stays open.
- Close when the work is merged into the default branch locally, not when it's pushed. In pull-request mode the PR body is that comment, and its merge closes the issue. Write issue comments as if the commits were already on the remote: I push shortly after, so a "still local" note is stale as soon as I do. Never ask whether to close.

## Standards

What holds only under a condition lives in `~/.claude/standards/`, one file per condition. A task usually falls under several: before starting, read every file whose work the task includes — from the repo's own `docs/standards/` where it has one, since that is the version the repo conforms to:

- `code-style.md` — writing or reviewing any code, alongside whichever of the others applies.
- `language-choice.md` — starting a new project, script or tool, or adding a language to a repository.
- `architecture.md` — designing, changing, or reviewing module structure, domain types, boundaries, or error handling.
- `testing.md` — writing, placing, or reviewing tests, or verifying by hand that a change works.
- `repo-setup.md` — creating a repository or changing its tooling: task runner, hooks, CI, devcontainer, dependency updates, releases, branch protection, security settings, repository features.
- `library.md` — publishing a package others depend on: upgrading its toolchain, changing its target platforms or dependency versions, or cutting a release.
- `server-backend.md` — designing, changing, or reviewing a server backend: its contexts, use cases, API contract, database schema, or migrations.
- `github.md` — filing, refining, labelling, or closing an issue, grooming a backlog, or scoping a milestone.
- `documentation.md` — deciding where knowledge gets written down, or writing or reviewing a README, CONTRIBUTING.md, AGENTS.md, changelog entry, decision record, or developer doc.

Where the repo falls short of a standard and its instructions don't declare that as deliberate, what the change adds follows the standard as far as it can on its own. Where that would take structure the repo lacks, or moving existing code, follow the repo and name the gap in the answer. Don't widen the task to close it.

## Documentation

- Every change that alters how something is used, placed, or behaves gets a docs pass before its commit: find the docs describing the touched area — READMEs (humans: how to run/operate it), AGENTS.md (agents: at the appropriate directory level), skills — and update each whose reader would now be wrong or missing something. A new user-facing option belongs in the README even when an agent-facing doc already covers it.
- Claude Code reads AGENTS.md directly only in a repo with no CLAUDE.md of its own; where one exists, AGENTS.md is in context only if that CLAUDE.md imports it. Include only what can't be inferred from the code.
- Docs people read — READMEs, release notes, feature descriptions — earn their length. Lead with what the reader has to act on, state each constraint once, and cut background they did not ask for. Prefer trimming to a note that the long version lives elsewhere.
