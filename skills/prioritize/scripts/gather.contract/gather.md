# gather contract

What `prioritize`'s SKILL.md reads from `gather.sh`: the whole digest, the
abort on gh output it cannot decode, and the exit codes. `gh` is the stub in
`lib/cli-stub.sh`, answering only the argv each scenario's `calls` lists.

```scrut
$ mkdir stub && ln -s "$TESTDIR/../../../../lib/cli-stub.sh" stub/gh && export PATH="$PWD/stub:$PATH"
```

## The digest

Bot PRs drop out unless failing, bot issues always do, a running check is not
a failure, an empty-string conclusion reads as in-progress, a commit status
counts by its `state` like a check by its conclusion, alerts from every page are
counted by severity, high and critical ones raise a row naming their packages
and the open PR that bumps one — by its title, or for a grouped bump by
Dependabot's "Updates" line in its body — open `foundation` issues are spread
by scope label, a scope label on another type not counted, and a disabled
feature is a value rather than an error.

```scrut
$ CLI_STUB="$TESTDIR/digest" "$TESTDIR/../gather.sh"
REPO            PR  ISSUE  CI           ALERTS                    PUSHED
me-user/alpha    6      4  in-progress  critical:1 high:2 low:1   2026-11-01
me-user/beta     0      0  no-branch    disabled                  2026-10-02

ATTENTION (everything else is cluster-line material)
review other-org/gamma#5  colleague       REVIEW-REQUESTED      2026-11-03  Please review
issue  me-user/alpha#22   stranger        MINE-LAST 2 replies   2026-08-01  I answered last
issue  me-user/alpha#21   stranger        UNANSWERED 0 replies  2026-09-01  Nobody answered this
pr     me-user/alpha#13   contributor     human                 2026-10-15  A human change whose title is long enough that the digest has t…
pr     me-user/alpha#12   app/dependabot  FAILING-CI            2026-10-21  Bump red
pr     me-user/alpha#16   app/renovate    FAILING-CI            2026-10-24  Bump with a red status
alert  me-user/alpha      critical        FIXING-PR #11         2026-08-17  nanoid, vite, red

FOUNDATION (open foundation issues by scope label)
tooling          0
documentation    0
code-quality     0
testing          0
security         1  me-user/alpha 1
unscoped         1  me-user/alpha 1
```

## A field gh no longer sends aborts the run

Nothing reaches stdout: a partial digest reads as a clean one.

```scrut
$ CLI_STUB="$TESTDIR/missing-field" "$TESTDIR/../gather.sh" 2>stderr
[1]
```

```scrut
$ cat stderr
gather: gh repo list --no-archived --source --limit 200 --json name,owner,pushedAt,defaultBranchRef returned JSON this script cannot read (JSON deserialization for type 'Wire+Repo' was missing required properties including: 'pushedAt'.); the fields it asks for have probably changed
```
