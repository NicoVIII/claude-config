---
name: add-dependabot
description: Set up or repair a repo's dependabot.yml. Use when I ask to add or set up Dependabot, enable dependency updates on a repo, watch a project's dependencies, group or cut down Dependabot PR noise, or fix a dependabot.yml that misses an ecosystem.
disable-model-invocation: true
---

Configure Dependabot version updates for one repository: inventory what the repo actually depends on, write `.github/dependabot.yml`, and validate it — since nothing local will tell you it is wrong.

Scope: the config file only. Triaging and merging the PRs it produces is `merge-dependabot`; verifying one risky bump is `verify-bump`. This skill does not enable security updates or the dependency graph (repository settings, not this file) and does not add `ignore` rules speculatively — add one only for a constraint the user states or the repo demonstrates, and say which it was.

Assume nothing about the repo's language or layout; read it first.

## Inventory the ecosystems

List the repo's tracked files (`git ls-files`) rather than walking the filesystem, which wanders into vendored, ignored and foreign-checkout directories and yields entries for things the repo does not build.

Map each manifest to an ecosystem and record the **directory holding it** — Dependabot only reads manifests in directories you point it at. Two that are easy to miss because nothing in the source tree looks like a dependency: `.github/workflows/*.yml` → `github-actions` (always at `/`), and `.devcontainer/devcontainer.json` → `devcontainers`.

Confirm every string against the schema's own enum rather than memory — the list changes, and a wrong string fails silently:

```bash
~/.claude/skills/add-dependabot/scripts/dependabot-schema.sh ecosystems
```

Report the inventory before writing, and name anything you are deliberately leaving out.

## Point each ecosystem at its directories

One `directory: /` when the manifests sit at the root. Otherwise use `directories:` with a glob per level the manifests actually occupy (`/bin/*`, `/packages/*/*`).

**Only `*` is documented; `**` is not.** Do not use `**` — if it fails to expand, that ecosystem is watched not at all, with no error anywhere. Prefer several explicit single-star globs over one clever pattern, and tell the user that a project added at a deeper level later needs its level added here.

## Group minor and patch updates, leave majors alone

Give every ecosystem **one** group for its routine updates, except `gitsubmodule`, whose bumps are commits without an update level:

```yaml
groups:
  minor-and-patch:
    patterns: ["*"]
    update-types: [minor, patch]
```

Majors match no group, so Dependabot opens one PR for each. Add no group for them: each needs its own verification, and in a shared PR one bad major holds back the rest. Never drop `update-types` from the `"*"` group either: `merge-dependabot` classifies a grouped PR at its **worst** member, so one major would strand every safe minor beside it.

The exception is packages that break unless they move together, such as `vite`, `vitest` and a vite plugin sharing one resolved vite. Give such a set a named group without `update-types`, so its majors land together too. List exact package names, and put it **above** `minor-and-patch`: Dependabot puts an update in the first group that matches. Add one only for a coupling the repo demonstrates or the user states. *(Untested: the set exists in one repo, but not yet beside a `minor-and-patch` group. Check that its PR holds the whole set.)*

Default the schedule to `weekly` unless the user says otherwise.

## Say what Dependabot cannot see

Do not let the config imply coverage it does not have. The recurring case: for `devcontainers`, Dependabot reads the Feature *references* (`ghcr.io/…/dotnet:2`) but not the tool versions pinned in Feature **options** (`"version": "10.0.110"`), which are arbitrary key/values. Include the entry anyway — it costs nothing and is the only automated watch there — and state plainly that those pinned versions remain a manual bump.

## Validate before committing

There is no local Dependabot linter, so check the file against the published schema — YAML syntax, every key and ecosystem string, the two requirements hidden in its `allOf` (a `schedule`, and exactly one of `directory`/`directories`), and any `**` glob:

```bash
~/.claude/skills/add-dependabot/scripts/dependabot-schema.sh check .github/dependabot.yml
```

It exits non-zero having listed its findings, and a clean run still does not prove Dependabot accepts the file. Say so, and tell the user where the real verdict appears: the repo's **Insights → Dependency graph → Dependabot** tab lists each config entry with its last-checked time and surfaces parse errors. *(Untested: not exercised in the session this skill came from — confirm the tab's wording before relying on it.)*

Comment the file: which decisions were deliberate, and what is *not* covered. Commit it following the repo's own workflow. The config is code and carries no agent marker.

## Stop and report

- The repo has no manifests Dependabot supports → say so and write nothing.
- A `dependabot.yml` already exists → treat this as an edit; change only what is missing or wrong, and never silently drop an existing `ignore` rule (it encodes a constraint you cannot see).
- The user wants security updates, auto-merge automation, or a private registry → out of scope; report what they would need instead.

*(Untested: the split was designed from `merge-dependabot`'s classification rule, not observed across real PRs — the first repo to run this should check that minors and patches arrive as one PR and each major as its own.)*

---

This skill is not yet battle-tested. At the end of the run, say briefly whether any instruction above was ambiguous, wrong, or needed a workaround. If none was and I corrected nothing during the run, log it instead: from the session repo's working directory run `~/.claude/bin/skill-refiner.sh <this skill's name> log run`, then commit the `HISTORY.md` line it names, alone, in the repo that holds the skill. Where that script does not exist, skip the logging.
