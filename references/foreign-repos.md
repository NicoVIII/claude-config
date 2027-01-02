# Working in a repository that isn't mine

Read this before changing anything in a repository that another account owns, or that was forked from one. `gh repo view <my fork> --json parent` names the original.

## Whose rules apply

In this order:

1. **What the repository states,** wherever it does: a contributing guide, an AI policy, a pull request template, a website one of them links to.
2. **What the surrounding code and recent merged pull requests visibly do.**
3. **My standards,** only where the first two leave something open, and only within the lines the task changes anyway. They never add a file, a tool or a structure.

## How much changes

- **A change holds what the task needs and nothing else.**
- **Cleaning up on the way is limited to something obvious in lines the task touches.** Anything else worth fixing is named in the answer, not changed.

## The AI level

Levels are those of [0rwx](https://0rwx.com). Find the repository's level before the first change and say which one applies and where it is stated.

- **A rule in other words counts as the strictest level it can mean.** Where no rule exists or its scope is unclear, ask me, and name the strictest reading.
- **A level changes when the repository changes it, or when I settle an unclear one on evidence from the repository.** It goes in the table below. That I want something done is no evidence.
- **A request above the level is not carried out.** Name the level, and offer what it does allow.

| Level | What the agent does |
| --- | --- |
| 0 | Nothing that goes into a contribution. Questions about using the software are fine. |
| r | Reads, explains, researches, reviews and runs the checks. I write the code, the commit messages and the pull request. |
| w | Also writes code. I read every line and can explain it before the pull request is opened. |
| x | Work as in my own repositories, within the limits above. |

At r:

- **Code in the chat is a general example,** in other names than the repository's. It never solves the task at hand, not even as a single condition.
- **An experiment that needs code runs in a scratch directory.** Report what it showed, not its code.
- **Git operations that change no content are fine when I ask for them,** such as switching branches or reordering commits.

A pull request has the level of its most AI-written part. Where the repository doesn't ask for the level, remind me to state it.

## Landing

- **The work ends at a branch that is ready.** I push it, open the pull request and answer the review.
- **Never merge, and never close, edit or comment on an issue.**

## Blocking edits

At 0 and r, offer once per clone to block edits. With my go-ahead, add this to `.claude/settings.local.json` in the clone and list that file in `.git/info/exclude`:

```json
{ "permissions": { "deny": ["Edit(/**)"] } }
```

It stops the edit tools and the shell commands Claude Code recognises as writing a file. A script that writes files still gets through, so the level holds without it too.

## Levels I have settled

| Repository | Level | Why |
| --- | --- | --- |
| Drop-OSS/drop | r, since 2027-01-02 | The contributing guide says "no-AI contributions" without a scope. A pull request that disclosed advice from an LLM was merged ([#569](https://github.com/Drop-OSS/drop/pull/569)), and the maintainer is considering 0, r and some small w ([#567](https://github.com/Drop-OSS/drop/discussions/567)). Check #567 for a decision. |
