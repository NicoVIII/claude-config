# in-devcontainer contract

What an agent that follows `CLAUDE.md` gets from `in-devcontainer.sh`: the
command's own output and exit code, or exit 125 and the reason why the
container cannot be used. `mise`, `docker` and `devcontainer` are the stub in
`lib/cli-stub.sh`, answering only the calls a scenario's `.calls` file lists, so
a refusal that started, created or entered a container would fail. The stub for
`devcontainer` is not on `PATH`: only the path `mise` answers with leads to it.

Git is real and works on a throwaway repository. The fixtures' container was
created on 2026-01-10, and the configuration is dated before that.

```scrut
$ export GIT_CONFIG_GLOBAL=/dev/null GIT_CONFIG_SYSTEM=/dev/null RUN="$TESTDIR/../in-devcontainer.sh" ROOT="$(pwd -P)/repo" && mkdir bin && mkdir pinned && ln -s "$TESTDIR/../../lib/cli-stub.sh" bin/docker && ln -s "$TESTDIR/../../lib/cli-stub.sh" bin/mise && ln -s "$TESTDIR/../../lib/cli-stub.sh" pinned/devcontainer && export PINNED="$PWD/pinned" CONFIG="$(cd "$TESTDIR/../.." && pwd -P)" PATH="$PWD/bin:$PATH" STUBS="$PWD/stubs" XDG_STATE_HOME="$PWD/state"
```

A commit's hook passes the identity on, and scrut restores the environment it
started with before each block. So every scenario clears it again.

```scrut
$ scenario() { unset GIT_AUTHOR_NAME GIT_AUTHOR_EMAIL GIT_COMMITTER_NAME GIT_COMMITTER_EMAIL && export CLI_STUB="$STUBS/$1" CLI_STUB_STATE="$STUBS/$1" && mkdir -p "$CLI_STUB" && cp "$TESTDIR"/fixtures/* "$CLI_STUB" && cp "$TESTDIR/$1.calls" "$CLI_STUB/calls" && sed -i "s|@ROOT@|$ROOT|g; s|@PINNED@|$PINNED|g; s|@CONFIG@|$CONFIG|g" "$CLI_STUB"/*; }
```

```scrut
$ git init --quiet -b main repo && cd repo && git config user.name "Ada L" && git config user.email ada@example.invalid && mkdir -p .devcontainer src app/.devcontainer app/src && echo '{}' | tee .devcontainer/devcontainer.json app/.devcontainer/devcontainer.json > src/keep && touch app/src/keep && git add . && git commit --quiet -m init && touch -d 2026-01-01 .devcontainer/* app/.devcontainer/*
```

## No container yet

It is created with the repository mounted at its host path as well.

```scrut
$ scenario missing && "$RUN" just check 2>stderr
ran in the container
```

```scrut
$ cat stderr && rm stderr
in-devcontainer: creating the container for .*/repo, which can take minutes (regex)
```

## A running container

The command runs in the directory the caller stands in, at the path an editor
attached to the container uses, and with the git identity that applies here.

```scrut
$ scenario running && cd src && "$RUN" just check; cd ..
ran in the container
```

The command's exit code comes through.

```scrut
$ scenario running && "$RUN" just test 2>&1
red
[7]
```

## The pinned devcontainer CLI is not installed

As on a new machine, or after an update of the pin. It is installed first.

```scrut
$ scenario uninstalled && cd src && "$RUN" just check 2>&1; cd ..
in-devcontainer: installing the pinned devcontainer CLI
ran in the container
```

Without it nothing is asked of docker, and no other copy is tried.

```scrut
$ scenario offline && "$RUN" just check 2>&1
in-devcontainer: installing the pinned devcontainer CLI
in-devcontainer: mise could not install the devcontainer CLI:
mise ERROR no network
[125]
```

## The CLI itself

Its arguments and exit code pass through, and docker is not asked first.

```scrut
$ scenario cli && "$RUN" --cli build --workspace-folder .
{"outcome":"success","containerId":"c1"}
```

```scrut
$ scenario cli && "$RUN" --cli up 2>&1
red
[7]
```

## A stopped container is started

```scrut
$ scenario stopped && "$RUN" just check
ran in the container
```

The command does not run in one that fails to start.

```scrut
$ scenario stuck && "$RUN" just check 2>&1
in-devcontainer: devcontainer up failed for .*/repo: (regex)
postCreateCommand failed
[125]
```

An identity set for one call wins over the configured one.

```scrut
$ scenario author && GIT_AUTHOR_NAME=Grace "$RUN" git commit
ran in the container
```

## The nearest configuration wins

```scrut
$ scenario nested && cd app/src && "$RUN" just check; cd ../..
ran in the container
```

## A worktree

It runs in the main checkout's container, at its host path.

```scrut
$ scenario running && git worktree add --quiet .claude/worktrees/w && cd .claude/worktrees/w && "$RUN" git commit
ran in the container
```

An editor's container has no such path. It serves the main checkout only.

```scrut
$ scenario editor && "$RUN" git commit 2>&1
in-devcontainer: the container does not mount the repository at its host path, without which git fails in a worktree. It is running, and recreating it cuts off whatever uses it, such as an editor or another session, so ask before running this with --recreate.
[125]
```

```scrut
$ cd "$ROOT" && scenario editor && "$RUN" just check
ran in the container
```

An ignored file is no difference between the two, and not a changed
configuration.

```scrut
$ scenario running && echo .env > .git/info/exclude && touch .devcontainer/.env && cd .claude/worktrees/w && "$RUN" git commit; cd "$ROOT"
ran in the container
```

A worktree that changes the configuration would get the wrong tools. Docker is
not even asked, so no container is created for it.

```scrut
$ scenario recreate && cd .claude/worktrees/w && echo '{ }' > .devcontainer/devcontainer.json && "$RUN" git commit 2>&1
in-devcontainer: this worktree configures the devcontainer differently from the main checkout, whose container it would use. Recreating does not help: use the devcontainer CLI directly for this worktree, as in-devcontainer.sh --cli <arguments>.
[125]
```

```scrut
$ cd "$ROOT" && git worktree add --quiet ../outside && cd ../outside && "$RUN" git commit 2>&1
in-devcontainer: this worktree lies outside the main checkout, so the container cannot see it. Put it inside, for example under .claude/worktrees/.
[125]
```

A file it cannot read is a failure of its own too.

```scrut
$ cd "$ROOT/.claude/worktrees/w" && ln -s nowhere .devcontainer/dangling && "$RUN" git commit 2>&1; rm .devcontainer/dangling
in-devcontainer: could not read or write a file it needs: .*/dangling.* (regex)
```

## A configuration newer than the container

Any file beside the JSON counts. A stopped container is not started first.

```scrut
$ cd "$ROOT" && scenario stopped && touch -d 2026-02-01 .devcontainer/post_create.sh && "$RUN" just check 2>&1
in-devcontainer: the container is older than .*/repo/.devcontainer/post_create.sh, so its tools may be outdated. It is stopped, so run this with --recreate without asking, and then the command again. (regex)
[125]
```

Someone may be at work in a running one, so replacing it takes a question.

```scrut
$ scenario running && "$RUN" just check 2>&1
in-devcontainer: the container is older than .*/repo/.devcontainer/post_create.sh, so its tools may be outdated. It is running, and recreating it cuts off whatever uses it, such as an editor or another session, so ask before running this with --recreate. (regex)
[125]
```

```scrut
$ scenario recreate && "$RUN" --recreate 2>&1; rm .devcontainer/post_create.sh
in-devcontainer: recreating the container for .*/repo, which can take minutes (regex)
```

## Failures of its own

```scrut
$ scenario broken && "$RUN" just check 2>&1
in-devcontainer: creating the container for .*/repo, which can take minutes (regex)
in-devcontainer: devcontainer up failed for .*/repo: (regex)
postCreateCommand failed
[125]
```

The container that may leave behind runs and is newer than its configuration,
but is not used until it has been set up again.

```scrut
$ scenario running && cd src && "$RUN" just check 2>&1; cd ..
in-devcontainer: setting up the container failed, was interrupted, or is still running in another call, which recreating it would break, so ask before running this with --recreate.
```

A stopped one is no exception: another call may be about to replace it.

```scrut
$ scenario stopped && "$RUN" just check 2>&1
in-devcontainer: setting up the container failed, was interrupted, or is still running in another call, which recreating it would break, so ask before running this with --recreate.
[125]
```

```scrut
$ scenario recreate && "$RUN" --recreate 2>/dev/null && scenario running && cd src && "$RUN" just check; cd ..
ran in the container
```

```scrut
$ scenario elsewhere && "$RUN" just check 2>&1
in-devcontainer: the container does not mount the repository from this path. Its configuration may set a workspaceMount, which this tool does not support.
[125]
```

```scrut
$ "$RUN" --rebuild 2>&1
in-devcontainer: unknown option --rebuild
usage: in-devcontainer.sh <command> [args]
       in-devcontainer.sh --recreate
       in-devcontainer.sh --cli <devcontainer arguments>
[125]
```

```scrut
$ git rm --quiet -r .devcontainer && "$RUN" just check 2>&1
in-devcontainer: no devcontainer.json between here and .*/repo (regex)
[125]
```

```scrut
$ cd .claude/worktrees/w && "$RUN" just check 2>&1
in-devcontainer: the container is created from the main checkout, which has no .*/repo/.devcontainer/devcontainer.json (regex)
[125]
```
