# survey contract

What `merge-bumps`'s SKILL.md reads from `survey.sh`: the merge method,
one labelled block per open bot PR, the empty case, and the aborts.
`gh` is the stub in `lib/cli-stub.sh`, answering only the argv each scenario's
`calls` lists.

```scrut
$ mkdir stub state && ln -s "$TESTDIR/../../../../lib/cli-stub.sh" stub/gh && export PATH="$PWD/stub:$PATH" CLI_STUB_STATE="$PWD/state"
```

## The survey

Mergeability is asked again while GitHub answers UNKNOWN (#1 gets UNKNOWN,
then CLEAN), a check still running is pending, a NEUTRAL or SKIPPED one is not
red, CI is green only on a SUCCESS (#1) and none where no check ran (#4) or
every check declined (#5), a Dependabot diff touching only lockfiles names each bump it does
not hold (#3) and none where it holds them all (#6), a body with no
dependency line falls back to the title, the body's release links come first
and the dependency's home only without them, a PR taking the same
dependency further supersedes the other, and at the same version one does that
edits every file of the other, at its new path where the base branch has moved it
(#7 by #8).

```scrut
$ CLI_STUB="$TESTDIR/survey" "$TESTDIR/../survey.sh"
merge-method: merge

PR #1  BOT=dependabot  LEVEL=patch  CI=green  MERGE=clean  FILES=manifest  REFRESH=no
  head: 1111111
  title: Bump lodash from 4.17.20 to 4.17.21
  bump: lodash 4.17.20 -> 4.17.21 (patch)
  superseded-by: #4

PR #2  BOT=dependabot  LEVEL=major  CI=red  MERGE=blocked  FILES=manifest  REFRESH=no
  head: 2222222
  title: Bump the actions group with 2 updates
  bump: actions/checkout 4 -> 5 (major)
  bump: actions/setup-dotnet 4.0.0 -> 4.1.0 (minor)
  failing: check https://example.test/runs/2
  notes: https://github.com/actions/checkout/releases
  notes: https://github.com/actions/setup-dotnet/releases

PR #3  BOT=dependabot  LEVEL=patch  CI=pending  MERGE=dirty  FILES=lock-only(packages.lock.json packages.lock.json)  REFRESH=no
  head: 3333333
  title: Bump Expecto from 10.2.1 to 10.2.3
  bump: Expecto 10.2.1 -> 10.2.3 (patch)
  missing: Expecto 10.2.3
  notes: https://github.com/haf/expecto

PR #4  BOT=dependabot  LEVEL=patch  CI=none  MERGE=clean  FILES=manifest  REFRESH=no
  head: 4444444
  title: Bump lodash from 4.17.20 to 4.17.23
  bump: lodash 4.17.20 -> 4.17.23 (patch)

PR #5  BOT=dependabot  LEVEL=patch  CI=none  MERGE=clean  FILES=manifest  REFRESH=no
  head: 5555555
  title: Bump serde from 1.0.200 to 1.0.201
  bump: serde 1.0.200 -> 1.0.201 (patch)

PR #6  BOT=dependabot  LEVEL=patch  CI=green  MERGE=clean  FILES=lock-only(pnpm-lock.yaml)  REFRESH=no
  head: 6666666
  title: Bump minimatch from 11.0.13 to 11.0.31
  bump: minimatch 11.0.13 -> 11.0.31 (patch)

PR #7  BOT=dependabot  LEVEL=major  CI=none  MERGE=dirty  FILES=manifest  REFRESH=no
  head: 7777777
  title: Bump YamlDotNet from 16.3.0 to 17.0.0
  bump: YamlDotNet 16.3.0 -> 17.0.0 (major)
  superseded-by: #8

PR #8  BOT=dependabot  LEVEL=major  CI=none  MERGE=clean  FILES=manifest  REFRESH=no
  head: 8888888
  title: Bump YamlDotNet from 16.3.0 to 17.0.0
  bump: YamlDotNet 16.3.0 -> 17.0.0 (major)
```

## Renovate's pull requests

Renovate lists its updates in a table and reports its release age as a commit
status. That status holds a PR back while it is pending (#16) and is no
evidence that CI ran (#17). A bump that changed a version range says what the
lockfile did: moved (#12), did not (#13), is one the survey cannot read (#14),
or moved in one project and not in the other (#19). A lockfile refresh it cannot
date has an unknown age, never a good one (#15), and a Dependabot bump of a
devcontainer feature is such a refresh (#18). A Renovate PR is never superseded
(#11 by #16): Renovate keeps a package's minor and major apart on purpose. Dating a Gleam lockfile asks hex.pm in-process, where this stub does not reach:
`survey.tests` covers it.

```scrut
$ CLI_STUB="$TESTDIR/renovate" "$TESTDIR/../survey.sh"
merge-method: merge

PR #11  BOT=renovate  LEVEL=minor  CI=green  MERGE=clean  FILES=manifest  REFRESH=no
  head: 11111111
  title: Update dependency casey/just to v1.60.0
  bump: casey/just 1.59.0 -> 1.60.0 (minor)
  notes: https://redirect.github.com/casey/just

PR #12  BOT=renovate  LEVEL=major  CI=green  MERGE=clean  FILES=manifest  REFRESH=no
  head: 12121212
  title: Update dependency glance to v7
  bump: glance >= 6.0.0 and < 7.0.0 -> >= 6.0.0 and < 8.0.0 (major)
  range: glance lockfile now at 7.0.1
  notes: https://hex.pm/packages/glance

PR #13  BOT=renovate  LEVEL=major  CI=green  MERGE=clean  FILES=manifest  REFRESH=no
  head: 13131313
  title: Update dependency lustre to v6
  bump: lustre >= 5.0.0 and < 6.0.0 -> >= 5.0.0 and < 7.0.0 (major)
  range: lustre lockfile did not move
  notes: https://hex.pm/packages/lustre

PR #14  BOT=renovate  LEVEL=major  CI=green  MERGE=clean  FILES=manifest  REFRESH=no
  head: 14141414
  title: Update dependency vite to v8
  bump: vite ^7.0.0 -> ^8.0.0 (major)
  range: vite lockfile not read (pnpm-lock.yaml)
  notes: https://vite.dev

PR #15  BOT=renovate  LEVEL=unclear(no bump found in the body or title)  CI=green  MERGE=clean  FILES=lock-only(pnpm-lock.yaml)  REFRESH=unknown(pnpm-lock.yaml)
  head: 15151515
  title: Lock file maintenance

PR #16  BOT=renovate  LEVEL=minor  CI=pending  MERGE=clean  FILES=manifest  REFRESH=no
  head: 16161616
  title: Update dependency casey/just to v1.61.0
  bump: casey/just 1.59.0 -> 1.61.0 (minor)
  notes: https://redirect.github.com/casey/just

PR #17  BOT=renovate  LEVEL=unclear(digest update)  CI=none  MERGE=clean  FILES=manifest  REFRESH=no
  head: 17171717
  title: Update docs/standards digest to c411af6
  bump: docs/standards d752cd1 -> c411af6 (unclear(digest update))
  notes: https://redirect.github.com/NicoVIII/standards

PR #18  BOT=dependabot  LEVEL=patch  CI=green  MERGE=clean  FILES=lock-only(devcontainer-lock.json)  REFRESH=unknown(devcontainer-lock.json)
  head: 18181818
  title: Bump the devcontainers group with 1 update
  bump: ghcr.io/devcontainers/features/github-cli 1.1.0 -> 1.1.3 (patch)

PR #19  BOT=renovate  LEVEL=major  CI=green  MERGE=clean  FILES=manifest  REFRESH=no
  head: 19191919
  title: Update dependency glance to v7
  bump: glance >= 6.0.0 and < 7.0.0 -> >= 6.0.0 and < 8.0.0 (major)
  range: glance moved in only 1 of 2 changed lockfiles
  notes: https://hex.pm/packages/glance
```

## No open PRs

Nothing beyond the PR list is asked: the merge method only matters once there
is something to merge.

```scrut
$ CLI_STUB="$TESTDIR/none" "$TESTDIR/../survey.sh"
no open bot PRs
```

## A repo allowing no merge method aborts

```scrut
$ CLI_STUB="$TESTDIR/no-method" "$TESTDIR/../survey.sh" 2>stderr
[1]
```

```scrut
$ cat stderr
survey: this repo allows no merge method; nothing here can be merged
```

## A check of neither known shape aborts

A rollup entry is a check run or a commit status. One that is neither must not
pass as a check without a result.

```scrut
$ CLI_STUB="$TESTDIR/unknown-check" "$TESTDIR/../survey.sh" 2>stderr
[1]
```

```scrut
$ cat stderr
survey: gh pr list --author app/dependabot --state open --limit 200 --json number,title,headRefOid,baseRefName,statusCheckRollup returned JSON this script cannot read (a check has neither 'conclusion' nor 'state'); the fields it asks for have probably changed
```
