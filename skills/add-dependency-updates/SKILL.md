---
name: add-dependency-updates
description: Set up or repair a repo's dependency updates, renovate.json and dependabot.yml. Use when I ask to add or set up Renovate or Dependabot, enable dependency updates on a repo, watch a project's dependencies, move a repo from Dependabot to Renovate, group or cut down bump PR noise, or fix a config that misses an ecosystem or a pinned tool version.
disable-model-invocation: true
---

Configure version updates for one repository: Renovate for everything except devcontainer features, Dependabot for those. Inventory what the repo actually depends on, write the configs, and validate them — since a dependency neither bot sees is reported by nobody.

Scope: `renovate.json`, `.github/dependabot.yml`, and the `renovate` comments in `devcontainer.json`. Triaging and merging the PRs they produce is `merge-bumps`; verifying one risky bump is `verify-bump`. This skill does not enable security updates or the dependency graph (repository settings) and does not add ignore rules speculatively — add one only for a constraint the user states or the repo demonstrates, and say which it was.

Assume nothing about the repo's language or layout; read it first.

## Inventory

List the repo's tracked files (`git ls-files`) rather than walking the filesystem, which wanders into vendored, ignored and foreign-checkout directories and yields entries for things the repo does not build.

List each manifest and the bot that will update it. Easy to miss, because nothing in the source tree looks like a dependency: `.github/workflows/*.yml`, `.gitmodules`, `mise.toml`, and in `.devcontainer/devcontainer.json` the base image, the features and the tool versions in their options.

Report the inventory before writing, and name anything you are deliberately leaving out.

## Renovate

```json
{
  "$schema": "https://docs.renovatebot.com/renovate-schema.json",
  "extends": ["github>NicoVIII/renovate-config"]
}
```

The preset sets the schedule, the 7 days of waiting, one group per ecosystem for minor and patch updates, and majors on their own. Read its [`default.json`](https://github.com/NicoVIII/renovate-config/blob/main/default.json) before adding anything, and repeat none of it. `renovate.json` holds beside it only what is particular to the repo, each rule with a `description` that says why.

The usual addition is packages that break unless they move together, such as `vite`, `vitest` and a vite plugin sharing one resolved vite. Give such a set a `packageRules` entry with `matchPackageNames`, listing exact names, and a `groupName`, without `matchUpdateTypes`, so its majors land together too. Add one only for a coupling the repo demonstrates or the user states. *(Untested — no repo has such a rule yet. Check that its PR holds the whole set.)*

## Tool versions in `devcontainer.json`

Renovate reads the base image and the versions of the official `node`, `go`, `python` and `ruby` features by itself. Every other tool version needs a comment directly above it, and one without it gets no updates, which nothing reports:

```jsonc
"ghcr.io/nicoviii/devcontainer-features/just:0": {
  // renovate: datasource=github-releases depName=casey/just
  "version": "1.59.0"
}
```

- Nothing may stand between the comment and the version's line. A feature written as `{ "version": "…" }` on one line has to be split over several.
- `datasource` and `depName` name where the tool is released. Check that the pinned version exists there, with or without a `v` in front: `gh api repos/casey/just/releases/tags/1.59.0 --jq .tag_name`.
- Editing `devcontainer.json` makes existing containers outdated. Say so.

## Dependabot

Only where the repo has a devcontainer. Renovate cannot refresh `devcontainer-lock.json`, so the features stay with Dependabot, and the file lists no other ecosystem:

```yaml
version: 2
updates:
  # Everything else is Renovate's, see renovate.json. It cannot refresh devcontainer-lock.json.
  - package-ecosystem: devcontainers
    directory: /
    schedule:
      interval: weekly
    cooldown:
      default-days: 7
    groups:
      devcontainer-features:
        update-types: [minor, patch]
```

Majors match no group, so each gets a PR of its own. Add no group for them: each needs its own verification, and `merge-bumps` classifies a grouped PR at its **worst** member, so one major would strand every safe minor beside it.

`directory` is the folder that holds `.devcontainer/`. For several, use `directories:` with a glob per level. **Only `*` is documented; `**` is not**: if it fails to expand, nothing is watched, with no error anywhere.

No devcontainer → no `dependabot.yml`.

## Moving a repo that has a `dependabot.yml`

- Carry every `ignore` rule over to `renovate.json`, or ask about it. It encodes a constraint you cannot see, so it never disappears silently.
- Reduce `dependabot.yml` only once Renovate has access to the repo (see below), or the ecosystems that leave it get no updates from either bot.
- List the open Dependabot PRs for ecosystems that move. Renovate will propose those updates again, so each is to be merged now or closed once Renovate's PR exists. Close none without asking.
- Search the docs for sentences about `dependabot.yml` that the move makes wrong.

## Validate before committing

```bash
npx --yes --package renovate@latest -- renovate-config-validator --strict --no-global renovate.json
~/.claude/skills/add-dependency-updates/scripts/dependabot-schema.sh check .github/dependabot.yml
```

The first needs Node.js and installs all of Renovate, so run it in a container where the repo has one with Node. Keep the `@latest`: without it, npx installed an outdated major version.

The second is for a repo that got a `dependabot.yml`. It checks YAML syntax, every key and ecosystem string, the two requirements hidden in the schema's `allOf` (a `schedule`, and exactly one of `directory`/`directories`), and any `**` glob. Both commands exit non-zero with their findings. A clean run proves neither that the bot accepts the file nor that it sees every dependency.

Commit following the repo's own workflow. The configs are code and carry no agent marker.

## Then check what the bots see

- **Access:** the [Renovate app](https://github.com/apps/renovate) needs access to the repo, which only the user can see and grant. A "Dependency Dashboard" issue by `app/renovate` shows it has access: `gh issue list --author app/renovate --state all`. None there → ask the user to grant it, and call the setup unfinished until then.
- **Coverage:** the dashboard lists every dependency Renovate detected. Compare it with the inventory once the configs are on the default branch: a dependency missing there gets no updates.
- **Dependabot:** the repo's **Insights → Dependency graph → Dependabot** tab lists each config entry with its last-checked time and surfaces parse errors. *(Untested — confirm the tab's wording before relying on it.)*

## Stop and report

- The repo has nothing either bot supports → say so and write nothing.
- A config already exists → treat this as an edit; change only what is missing or wrong.
- The user wants security updates, auto-merge automation, or a private registry → out of scope; report what they would need instead.

---

This skill is not yet battle-tested. At the end of the run, say briefly whether any instruction above was ambiguous, wrong, or needed a workaround. If none was and I corrected nothing during the run, log it instead: from the session repo's working directory run `~/.claude/tools/skill-refiner.sh <this skill's name> log run`, then commit the `HISTORY.md` line it names, alone, in the repo that holds the skill. Where that script does not exist, skip the logging.
