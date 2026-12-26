# repo-settings contract

What `audit-standards`' SKILL.md reads from `repo-settings.sh`: one line per
repository, its gaps, what `--fix` changed, and what is left to the reader. `gh` is the stub in
`lib/cli-stub.sh`, answering only the argv each scenario's `calls` lists, so a
write no scenario expects fails.

```scrut
$ mkdir stub state && ln -s "$TESTDIR/../../../../lib/cli-stub.sh" stub/gh && export PATH="$PWD/stub:$PATH" CLI_STUB_STATE="$PWD/state"
```

## Every repository

Pull requests and an up-to-date check are asked for only after a stable 1.0
tag: `monorepo` has a pre-release, a moving tag and a per-package tag. A private
repository is judged on branch deletion, its description and security updates
alone, one without commits on everything but its rulesets. A private repository's
`security_and_analysis` lacks the features it is not offered.

```scrut
$ CLI_STUB="$TESTDIR/all" "$TESTDIR/../repo-settings.sh" --all
me/bare
  gap (--fix): merged branches are not deleted automatically
  gap (by hand): no description
  gap (--fix): Dependabot security updates are off
  gap (--fix): private vulnerability reporting is off
  gap (--fix): secret scanning is off
  gap (--fix): push protection is off
  gap (--fix): default branch allows force pushes and deletion
me/empty: ok (no commits: rulesets not checked)
me/hidden (private: rulesets, private reporting and secret scanning not checked)
  gap (--fix): merged branches are not deleted automatically
  gap (by hand): description opens with "This project" instead of saying what the repository is
  gap (--fix): Dependabot security updates are off
me/monorepo: ok
me/outdated
  gap (by hand): pull requests need 1 approval(s), which a sole maintainer cannot give
  gap (by hand): required checks do not need an up-to-date branch
  gap (by hand): required check "build (ubuntu-latest, 10.0.201)" seems to carry a tool version in its name
me/partial
  gap (by hand): default branch allows force pushes, although the repository has rulesets
  gap (by hand): ruleset "Loose" has bypass actors
me/stable: ok
me/unguarded
  gap (by hand): released 1.0 or later, but pull requests are not required
  gap (by hand): released 1.0 or later, but no status check is required

left to you:
  whether the description matches the README's opening sentence
  whether the website field is set where there is a site
  whether Discussions, the wiki and Projects are off unless the repository uses them
  a SECURITY.md of the repository's own; without one it gets the shared policy
  whether the required check is the job that runs `just check`
  deviations the repository declares
"1.0" is read from tags like v1.2.0, not from per-package tags
```

## Fixing

The report after the fixes is a second reading of GitHub. A repository that
already has a ruleset is left alone.

```scrut
$ CLI_STUB="$TESTDIR/fix" "$TESTDIR/../repo-settings.sh" --all --fix
fixed: me/bare: merged branches are now deleted automatically
fixed: me/bare: Dependabot alerts and security updates are now on
fixed: me/bare: private vulnerability reporting is now on
fixed: me/bare: secret scanning is now on
fixed: me/bare: push protection is now on
fixed: me/bare: added a ruleset against force pushes and deletion

me/bare: ok
me/partial
  gap (by hand): default branch allows force pushes, although the repository has rulesets

left to you:
  whether the description matches the README's opening sentence
  whether the website field is set where there is a site
  whether Discussions, the wiki and Projects are off unless the repository uses them
  a SECURITY.md of the repository's own; without one it gets the shared policy
  whether the required check is the job that runs `just check`
  deviations the repository declares
"1.0" is read from tags like v1.2.0, not from per-package tags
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
