---
name: kickoff
description: Pick what to start with in the current repository — one concrete recommendation, not a ranked list. Use when I ask what to work on in this repo, what to pick up here, where to start after /prioritize pointed me at a repo, or say kickoff. Cross-repo triage is prioritize, not this.
---

Answer "I'm in this repo now — what do I start with?" with one concrete
recommendation. Read-only: nothing here writes to GitHub or the repo.

Scope is the repo you are `cd`'d into. Work the tiers in order and stop at the
first that yields a candidate — read a lower tier only when everything above
came up empty, or to fill the runners-up when the winning tier has fewer than
three candidates. The convention being read: issues are the backlog; an open milestone, where
present, names the current focus. Where the repo's AGENTS.md or CLAUDE.md points
at an in-repo list of open work (a roadmap section, a TODO doc), that list is
backlog too: read its open items once and rank them in tiers 2 and 4 beside the
issues, by the same rules. All three are optional signals — a repo using none
still gets an answer from the tiers that apply.

## Tier 1 — blocked or bleeding

Objective problems that stall everything else; no judgment calls here.

```sh
default=$(gh repo view --json defaultBranchRef -q .defaultBranchRef.name)
gh run list --branch "$default" --limit 10 --json workflowName,conclusion,createdAt,url
gh pr list --state open --json number,title,author,isDraft,reviewDecision,statusCheckRollup,updatedAt \
  --jq '.[] | {number,title,author:.author.login,isDraft,reviewDecision,updatedAt,checks:([.statusCheckRollup[].conclusion]|unique)}'
gh api "repos/{owner}/{repo}/dependabot/alerts?state=open" --jq length
```

- **Red CI** — judge the latest *completed* run per workflow (an empty
  `conclusion` means still running — skip it); an old red superseded by a
  green is history, not a blocker.
- **Security alerts** — a 403/404 from the alerts endpoint means no access or
  not enabled: say so in the report and move on, never treat it as zero.
- **Dated failures** — an issue or backlog item stating that something fails
  at a date or limit with nothing to stop it: a certificate renewed only by
  hand, a version nearing end of life, a filling quota. Run tier 2's query and
  read the backlog now (tier 2 reuses both). Count only risks an item states,
  never ones you infer. Check the date read-only where reachable (certificate:
  `echo | openssl s_client -connect <host>:443 -servername <host> 2>/dev/null | openssl x509 -noout -enddate`).
  Past or within 30 days: candidate here. Later: tier 4. Uncheckable: tier 2,
  and the report gives the command to check it. *(Untested — the 30-day window
  is a guess; confirm on the first run that checks a date.)*
- **PRs waiting on you** — review requested from you, or your own PR with
  changes requested, red checks, or green-and-unmerged. Bot dependency bumps
  are not PRs waiting on you: one or two open bumps are no candidate at any
  tier, whatever their checks say. Only 3 or more open become one tier-1
  candidate — "run `/merge-dependabot`" — so the pile is cleared before it
  reaches Dependabot's open-PR limit and updates stop arriving.

Severity order when several hit: red default-branch CI, then security alerts,
then dated failures, then stalled PRs. Recommend the worst and stop.

## Tier 2 — keep the lights on

```sh
gh issue list --state open --limit 200 --json number,title,labels,milestone,createdAt,blocking \
  --jq '.[] | "\(.number)\t[\([.labels[].name]|join(","))]\t\(.milestone.title // "-")\t\(.milestone.dueOn // "")\t\(.createdAt[0:10])\tblocks:\(.blocking.totalCount)\t\(.title)"'
```

Never add `body` to that call. Fetch bodies only for suspected defects and risks, via
`gh issue view <n> --json body`. The `blocks:` column counts the issues GitHub
records as blocked by this one, and it is the only dependency tiers 3 and 4
count between issues: a `#n` in an issue's prose is not a blocker, whatever the
prose says. Items on an in-repo list have no such column; among them, an item
the list says outright is blocked on another counts as blocked by it. "Related"
or "see" does not count.

A defect is an issue describing broken shipped behavior. Where the repo's label
set has a `bug` label (`gh label list --json name -q '.[].name'`), that label is
the maintainer's own verdict: an issue without it is not a defect here, however
its text reads. Only where the repo has no `bug` label is it inferred from the
text (crash, error, wrong result, "worked before"). The gate for this tier: **a
real user hits it in normal use**. Cosmetic glitches, papercuts with a
workaround, and error paths the user only reaches once something else has
failed drop to tier 4, wrong state left behind or not — and when genuinely
unsure, so does the issue: the milestone wins ties.

A latent risk enters this tier too, `bug` label or not: an item stating that a
failure would lose what cannot be recreated (no backup or off-site copy, unique
data on one disk), or a dated failure tier 1 could not check. As there, count
only what the item states. *(Untested — whether latent risks crowd out real
defects; confirm on a repo with both.)* Rank defects and latent risks together
by blast radius — for a risk, what would be lost — then age.

## Tier 3 — declared focus

From the milestones on the issues above — that column is the whole set that
matters: a milestone with no open issue holds no candidate. Nearest `dueOn`
wins; one open milestone needs no due date; several with none is a question —
ask me which is current instead of guessing. Then read the winning milestone's
own description once — `gh api "repos/{owner}/{repo}/milestones?state=open" --jq
'.[] | "\(.title)\n\(.description)"'` — it states what the release promises,
and the report names which part of that promise the recommendation serves.

Rank by how much each issue unblocks: its `blocks:` count, whether the blocked
issues are in the milestone or not, minus any whose work has already landed —
a milestone issue whose commits are in `git log` is done but unclosed, so say
so. Break ties on blast radius, then age, as in tier 2; read the contenders'
bodies, not just their titles.

## Tier 4 — ranked backlog

Everything left, including the defects that failed the tier-2 gate. Rank:
unblocks other issues, then items stating they worsen while waiting (a dated
failure past tier 1's window, growing drift), then defect over idea, then older
first. Age is the last tie-break, never urgency. Recommend the top.

## Tier 5 — nothing to do

Say so plainly. If the backlog is sizeable but produced no candidate you would
defend, that is a legibility problem, not a ranking problem — suggest `/groom`
and stop. Never invent work to have a recommendation.

## Report

One line first: **start with X because Y (tier N)**. Then at most two
runners-up, one line each, so I can veto without a re-run. Then stop: do not
begin the work, do not open or edit issues, do not post anywhere — wait for my
pick.

---

This skill is not yet battle-tested. At the end of the run, say briefly whether any instruction above was ambiguous, wrong, or needed a workaround. If none was and I corrected nothing during the run, log it instead: from the session repo's working directory run `~/.claude/bin/skill-refiner.sh <this skill's name> log run`, then commit the `HISTORY.md` line it names, alone, in the repo that holds the skill. Where that script does not exist, skip the logging.
