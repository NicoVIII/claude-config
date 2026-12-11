# repo-settings contract

What `audit-standards`' SKILL.md reads from `repo-settings.sh`: one line per
repository, its gaps, and what `--fix` changed. `gh` is the stub in
`lib/cli-stub.sh`, answering only the argv each scenario's `calls` lists, so a
write no scenario expects fails.

```scrut
$ mkdir stub state && ln -s "$TESTDIR/../../../../lib/cli-stub.sh" stub/gh && export PATH="$PWD/stub:$PATH" CLI_STUB_STATE="$PWD/state"
```

## Every repository

Pull requests and an up-to-date check are asked for only after a stable 1.0
tag: `monorepo` has a pre-release, a moving tag and a per-package tag. A private
repository and one without commits are judged on branch deletion alone.

```scrut
$ CLI_STUB="$TESTDIR/all" "$TESTDIR/../repo-settings.sh" --all
me/bare
  gap (--fix): merged branches are not deleted automatically
  gap (--fix): default branch allows force pushes and deletion
me/empty: ok (no commits: rulesets not checked)
me/hidden (private: rulesets not checked)
  gap (--fix): merged branches are not deleted automatically
me/monorepo: ok
me/outdated
  gap (by hand): required checks do not need an up-to-date branch
  gap (by hand): required check "build (ubuntu-latest, 10.0.201)" seems to carry a tool version in its name
me/partial
  gap (by hand): default branch allows force pushes, although the repository has rulesets
  gap (by hand): ruleset "Loose" has bypass actors
me/stable: ok
me/unguarded
  gap (by hand): released 1.0 or later, but pull requests are not required
  gap (by hand): released 1.0 or later, but no status check is required
```

## Fixing

The report after the fixes is a second reading of GitHub. A repository that
already has a ruleset is left alone.

```scrut
$ CLI_STUB="$TESTDIR/fix" "$TESTDIR/../repo-settings.sh" --all --fix
fixed: me/bare: merged branches are now deleted automatically
fixed: me/bare: added a ruleset against force pushes and deletion

me/bare: ok
me/partial
  gap (by hand): default branch allows force pushes, although the repository has rulesets
```

## A refused fix aborts, after naming what was changed

```scrut
$ CLI_STUB="$TESTDIR/refused" "$TESTDIR/../repo-settings.sh" --fix 2>stderr
fixed: me/bare: merged branches are now deleted automatically
[1]
```

```scrut
$ grep -o 'HTTP 404' stderr
HTTP 404
```

## A fork aborts

```scrut
$ CLI_STUB="$TESTDIR/fork" "$TESTDIR/../repo-settings.sh" 2>stderr
[1]
```

```scrut
$ cat stderr
repo-settings: me/theirs is a fork; the standard is for repositories of your own
```

## Bypass actors GitHub does not show abort

Without write access the field is missing, which must not read as "nobody".

```scrut
$ CLI_STUB="$TESTDIR/unseen-bypass" "$TESTDIR/../repo-settings.sh" 2>stderr
[1]
```

```scrut
$ grep -o "including: 'bypass_actors'" stderr
including: 'bypass_actors'
```

## An unknown argument changes nothing

```scrut
$ "$TESTDIR/../repo-settings.sh" --fixx 2>&1
usage: repo-settings.sh [--all] [--fix]
[2]
```
