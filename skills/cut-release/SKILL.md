---
name: cut-release
description: Cut a release of the current repo — whether one is worth it, which version, then prepare, tag and check what was published. Use when I ask whether a release makes sense, which version or semver bump fits, to prepare, cut, tag or publish a release or new version, or to check that a release went out.
---

Take the repo you are `cd`'d into from "unreleased changes" to a published, checked version. The repo's own release procedure gives the steps; this skill adds the judgement around them.

Not this skill's job: choosing what a release should contain (`scope-milestone`), or building a release pipeline. Asked only whether to release or which bump, stop after **Present**.

## Read the procedure

```sh
git grep -niE '^#+ .*releas' -- '*.md' ':!CHANGELOG.md'
git grep -nE 'tags:|refs/tags' -- .github/workflows
```

Read the section that describes cutting a release, and the workflow a tag triggers. Where they differ from this skill, they win; carry out each of their steps at the point below where it fits. Read the Releases section of `repo-setup.md` and the Changelog section of `documentation.md`, plus `library.md` if the repo publishes a package: from `docs/standards/` in this repo where it exists, else `~/.claude/standards/`.

No written procedure and no tag workflow → say so, propose `/file-issue`, and stop. *(Untested — both repos this was written from had both.)*

## Check the state

```sh
git fetch --tags && git status -sb
LAST=$(git describe --tags --abbrev=0 --match '<tag-prefix>v*' origin/HEAD)  # the tag form the procedure names
git log --oneline "$LAST"..origin/HEAD
git log --oneline "$LAST"..origin/HEAD -- .github/workflows .github/actions .github/scripts
gh run list --workflow <file of the check workflow> --branch "$(gh repo view --json defaultBranchRef -q .defaultBranchRef.name)" --limit 3 --json databaseId,headSha,status,conclusion
gh api "repos/{owner}/{repo}/milestones" --jq '.[] | "\(.title)\topen=\(.open_issues)"'
```

- Red or unfinished CI on the default branch, or open issues in this version's milestone: report as blockers.
- Release workflow changed since `$LAST`: its publishing path has not run yet. Say so, and name any setup outside the repo it needs and you cannot see (registry policy, secret), for me to confirm.
- No such tag: this is the part's first release. Judge everything that ships as new, and run the workflow log from the newest tag of any part: `git describe --tags --abbrev=0 origin/HEAD`. No tag at all: the publishing path has never run.
- Tags for several separately versioned parts: ask which part unless the request names it, and use that part's tag form below.

## Judge the release

Judge by what users get, never by commit titles or changelog headings: an "Added" entry can be package metadata, and forty commits can change nothing that ships.

1. Diff the shipped sources since `$LAST`, the project file and the README included — registries display the README.
2. For a package, build it with the repo's recipe, download the published one, and compare file lists and metadata. For NuGet, with `<id>` in lowercase:

   ```sh
   curl -sfL -o old.zip https://api.nuget.org/v3-flatcontainer/<id>/<version>/<id>.<version>.nupkg
   unzip -l old.zip; unzip -p old.zip '*.nuspec'
   ```

**Worth it?** Yes when users would notice something, a defect in the packaging or the displayed README included. When nothing that ships changed, recommend against and stop.

**Bump**, by the scheme the repo's procedure names, else by what it ships. The scheme rule is in the Releases section of `repo-setup.md`; a pinned copy may predate it, and then this table stands alone. *(Only the library row is tested — confirm the others on the first release of each kind.)*

| Ships | major | minor | patch |
|---|---|---|---|
| Library, or a tool other code calls | something a user relies on breaks, or a lower bound rises | new capability in what they call or run | everything else |
| Application others operate | upgrading needs a step beyond the usual one, such as changed configuration or a manual migration | new feature, or a reworked interface | everything else |
| Game or desktop application | a new stage in the product's life | new content or features | only fixes |

- Deployed continuously, with nobody choosing when to upgrade: it carries no version. Say so and stop.
- Fits two rows, or none clearly: ask which one applies, with your recommendation.
- Game or desktop application: the major, 1.0 included, is my call. Never pick it yourself; say so when the changes look like one.
- The other two rows, below 1.0: what would be a major bumps the minor. *(Untested — the originating release was 2.0.1.)*

A repo may already declare the next version provisionally: check it against this judgement instead of bumping it again.

**Changelog**: match it against the diff in both directions. Add what users would notice and the entries miss; question entries nothing in the diff supports.

## Present

Give the verdict with its reasons, the version and why not the neighbouring bump, the changelog gaps, and the blockers. Ask whether to prepare it, then wait. Skip the question if I already asked for the release to be prepared or cut, unless there is a blocker.

## Prepare

On a branch `release-<version>`:

1. Set the declared version, turn the unreleased section into this version's, dated today, and make the procedure's other edits.
2. Preview the notes with the recipe CI uses.
3. Build the artifact and use it as a consumer would. The repo's tests run on its sources, so they don't cover this.
   - **Library**: in a scratch project outside the repo, reference the built package, call the main API, assert on results, and run it on every target the package claims. Point the package manager at a throwaway cache (`NUGET_PACKAGES=<scratch>/cache` for NuGet): a local build left in the normal cache later hides the published package of the same version.
   - **Application or image**: start it and check that it answers and reports the version. *(Untested — the originating run released a library.)*
   - **Anything else**, such as a CI action or a devcontainer feature: run it through the tool its users run it with. Where the repo's tests already do that with the files that ship, their run on the release commit counts; say so.
4. Run `just check`, then commit. The message says why this bump.
5. Where changes land by pull request, open one that lists what was verified and what must be true before tagging, and wait for its checks. Right after creation `gh pr checks` says "no checks reported": retry until they appear. End the body with an agent marker such as `🤖 Written by code assistant`.

Leave the branch unmerged: the changelog date must be the day of the tag.

## Confirm, then tag

Stop and ask for one go-ahead that covers merging, tagging and pushing. Name the version, the registries it goes to, whether it can be withdrawn there (nuget.org: unlisted, never deleted), and any setup still unconfirmed. An earlier "prepare the release" is not this go-ahead. Where the procedure reserves the tag push for me, give me the commands instead and continue at step 4 once I have pushed.

Once I give it:

1. If the date has changed since, correct the changelog first and let the checks run again.
2. Land the branch, update the local default branch, and confirm `HEAD` is the release commit. Without pull requests, push the default branch too.
3. Run the notes recipe once more, then push only this tag. `<tag>` is the form the procedure names, e.g. `v<version>` or `<part>/v<version>`:

   ```sh
   git tag <tag> && git push origin <tag>
   ```

4. Find the run with `gh run list --branch <tag>` (it takes a few seconds to appear) and follow it with `gh run watch <id> --exit-status`.

If the run fails, read `gh run view <id> --log-failed` and check what has already been published. *(Untested — the originating run passed first time.)*

- Cause outside the repo (missing policy, outage): rerun once it is fixed, if the workflow can be repeated safely.
- Cause in the repo: a rerun uses the files at the tag, so it needs a new commit. If nothing was published, ask me before moving the tag. If anything was, the fix is the next patch version.

## Verify what was published

A green run is not evidence. Look at each place it published to:

- **Registry**: download the version and check its contents, metadata, and the commit it records against `git rev-parse <tag>`. Indexing can take several minutes: poll for up to ten, then report it as pending rather than failed.
- **Release page**: `gh release view <tag>` shows the right notes, the assets, and neither draft nor prerelease unless intended.
- Whatever else the procedure names.

Then carry out the procedure's steps after the release, close the version's milestone, and close issues this release completes, with a comment saying what was verified and what was not, ending in the agent marker.

Report the version, the links, and anything not covered. Stop there: no next milestone, no further work.

---

This skill is not yet battle-tested. At the end of the run, say briefly whether any instruction above was ambiguous, wrong, or needed a workaround. If none was and I corrected nothing during the run, log it instead: from the session repo's working directory run `~/.claude/tools/skill-refiner.sh <this skill's name> log run`, then commit the `HISTORY.md` line it names, alone, in the repo that holds the skill. Where that script does not exist, skip the logging.
