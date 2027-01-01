default:
    @just --list

# Copy the tracked permission allowlist into the untracked user settings.
#
# Claude Code reads exactly one user-scope file, `settings.json`, and that file
# is not tracked: it also holds `theme`, `tui` and `effortLevel`, which the
# `/config` menu rewrites and which are machine preferences rather than config
# worth versioning. Splitting them means `permissions.json` can be reviewed in
# a diff while the volatile keys stay out of the history entirely.
#
# `.permissions` is replaced, not merged, so deleting a rule here deletes it
# locally too — the tracked file is the whole truth about permissions. That is
# only safe because "always allow" writes to a project's settings.local.json
# rather than up here, so nothing lands in the user scope except by hand.
sync-permissions:
    #!/usr/bin/env bash
    set -euo pipefail
    [[ -f settings.json ]] || echo '{}' > settings.json
    tmp=$(mktemp)
    jq --slurpfile p permissions.json '.permissions = $p[0].permissions' \
        settings.json > "${tmp}"
    mv "${tmp}" settings.json

# Typecheck every F# project in the repo.
#
# The project list comes from the git index rather than a glob: ~/.claude is
# full of untracked state (session-env/, file-history/, other people's
# checkouts) that a `**/*.fsproj` walk would wander into. The index is exactly
# the allowlist .gitignore defines, and it already contains staged new projects,
# so a helper added in the same commit is checked before it lands.
typecheck: (require "dotnet")
    #!/usr/bin/env bash
    set -euo pipefail
    git ls-files -z '*.fsproj' | while IFS= read -r -d '' proj; do
        echo "==> $proj"
        dotnet build --nologo "$proj"
    done

# Run the test suites.
#
# Listed by hand, unlike typecheck's project list: a `*.tests` glob over the
# index would also match a suite in a foreign checkout that happened to be
# tracked here, and there are few enough of these to name.
#
# Git's own variables are dropped first, as in `contract` and for its reason:
# the skill-refiner harness runs `git init` in a throwaway session repo.
test: (require "dotnet")
    #!/usr/bin/env bash
    set -euo pipefail
    unset $(git rev-parse --local-env-vars)
    dotnet run --project tools/skill-refiner.tests
    dotnet run --project skills/merge-bumps/scripts/survey.tests
    dotnet run --project skills/add-devcontainer/scripts/feature-probe.tests
    dotnet run --project skills/add-dependency-updates/scripts/dependabot-schema.tests
    dotnet run --project skills/prioritize/scripts/gather.tests

# Lint and format-check every shell script in the repo.
#
# Same index-driven file list as typecheck, for the same reason, and `-r` so an
# empty list is a no-op rather than a tool invoked with no arguments.
#
# shellcheck runs with every optional check enabled (`-o all`), not just the
# default severity. The scripts here are few and short, so the style rules cost
# nothing to satisfy, and the opt-in ones are the ones with teeth: SC2312 is
# what caught `failing-log.sh` guarding a pipeline by an exit status `head`
# always made zero, leaving its fallback branch silently dead.
shell: (require "shellcheck" "shfmt")
    #!/usr/bin/env bash
    set -euo pipefail
    git ls-files -z '*.sh' | xargs -0 -r shellcheck -o all -S style
    git ls-files -z '*.sh' | xargs -0 -r shfmt -d

# Run the contract suites: each tool's output matched whole, through the path
# its SKILL.md names, with `lib/cli-stub.sh` standing in for the gh a tool
# calls.
#
# Named by hand for the same reason as `test`.
#
# Git's own variables are dropped first. A pre-commit hook in a linked worktree
# is handed GIT_DIR, and every git command a suite runs in its throwaway repo
# then acts on this repository instead: `git init` rewrote `core.worktree` here,
# and a suite that commits would have committed here. `--local-env-vars` is
# git's list of what binds a process to one repository.
contract: (require "scrut")
    #!/usr/bin/env bash
    set -euo pipefail
    unset $(git rev-parse --local-env-vars)
    scrut test tools/skill-refiner.contract
    scrut test tools/claude-md-growth.contract
    scrut test tools/in-devcontainer.contract
    scrut test skills/prioritize/scripts/gather.contract
    scrut test skills/prioritize/scripts/failing-log.contract
    scrut test skills/merge-bumps/scripts/survey.contract
    scrut test skills/audit-standards/scripts/repo-settings.contract

# Say how far CLAUDE.md has grown since its last compaction. It is a
# report, so the hook calls it and `check` does not.
claude-md-growth:
    tools/claude-md-growth.sh .

# The single entry point lefthook and CI both call, so neither can drift from
# the other. Add new checks here, never to the workflow.
#
# The requirement names every tool up front, so a container missing several
# reports them in one run instead of one per attempt.
check: (require "dotnet" "scrut" "shellcheck" "shfmt") typecheck test contract shell

# Fail early, naming the missing tools, instead of a bare "command not found".
#
# Deliberately no install hint: ~/.claude is mounted into other repos'
# devcontainers, and an agent there that is told how to install a tool installs
# it in a container it doesn't belong in. What it needs instead is the rule it
# can't see from there (.claude/CLAUDE.md loads only in sessions started here)
# and where the suite does run.
[private]
require +tools:
    #!/usr/bin/env bash
    set -euo pipefail
    missing=()
    for tool in {{ tools }}; do
        command -v "${tool}" >/dev/null || missing+=("${tool}")
    done
    ((${#missing[@]} == 0)) && exit 0
    {
        echo "error: not installed here: ${missing[*]}"
        echo "A commit of only Markdown and skills doesn't need \`just check\`: the pre-commit hook runs what the staged paths require."
        echo "To run the full suite, work inside the claude-config devcontainer."
    } >&2
    exit 1
