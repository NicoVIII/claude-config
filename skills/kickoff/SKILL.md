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
present, names the current focus. An in-repo list of open work is
backlog too — any roadmap, TODO or backlog section in the repo's tracked
Markdown (`git grep -niE '^#+ .*(roadmap|todo|backlog)' -- '*.md'`), whether or
not an agent doc points at it: read its open items once and rank them in tiers
2 and 4 beside the issues, by the same rules.

Count only what GitHub records or an item states outright, never what you infer,
except in the check before a tier 3 or 4 report. A dependency between issues is GitHub's
blocked-by relation — the `blocks:` and `blocked-by:` columns in tier 2's query
— not a `#n` in prose; on an in-repo list, an item the list says is blocked on
another. An item with an open blocker is no candidate in any tier; its blocker
is, ranked at least as high. A blocker in another repo is no candidate either:
where the item it blocks would otherwise be the pick or a runner-up, the report
names both in one closing line. "Related" or "see" never counts. A risk (tiers 1
and 2) counts only where an item names it.

## Tier 1 — blocked or bleeding

```sh
default=$(gh repo view --json defaultBranchRef -q .defaultBranchRef.name)
gh run list --branch "$default" --limit 10 --json workflowName,conclusion,createdAt,url
gh pr list --state open --json number,title,author,isDraft,reviewDecision,statusCheckRollup,updatedAt \
  --jq '.[] | {number,title,author:.author.login,isDraft,reviewDecision,updatedAt,checks:([.statusCheckRollup[].conclusion]|unique)}'
gh api "repos/{owner}/{repo}/dependabot/alerts?state=open" \
  --jq '.[] | "\(.security_advisory.severity)\t\(.dependency.package.name)\t\(.dependency.manifest_path)\t\(.security_vulnerability.first_patched_version.identifier // "-")"'
```

- **Red CI** — judge the latest *completed* run per workflow (an empty
  `conclusion` means still running — skip it); an old red superseded by a
  green is history, not a blocker.
- **Security alerts** — a 403/404 from the alerts endpoint means no access or
  not enabled: say so in the report and move on, never treat it as zero.
- **Dated failures** — an issue or backlog item stating that something fails
  at a date or limit with nothing to stop it: a certificate renewed only by
  hand, a version nearing end of life, a filling quota. Run tier 2's query and
  read the backlog now (tier 2 reuses both). Check the date read-only where reachable (certificate:
  `echo | openssl s_client -connect <host>:443 -servername <host> 2>/dev/null | openssl x509 -noout -enddate`).
  Past or within 30 days: candidate here. Later: tier 4. Uncheckable: tier 2,
  and the report gives the command to check it. *(Untested — the 30-day window
  is a guess; confirm on the first run that checks a date.)*
- **PRs waiting on you** — review requested from you, or your own PR with
  changes requested, red checks, or green-and-unmerged. Bot dependency bumps
  are not PRs waiting on you and never a tier-1 candidate, whatever their
  checks say: a security alert they fix is already one above. Their pile
  ranks in tier 2.
- **Standards bump** — an open bot PR whose title names `docs/standards` is
  never merged: it signals that `/audit-standards` is due. Not a tier-1
  candidate; note its number for tier 4 and the report.
- **Due lines** — `git grep -nE 'Due: 20[0-9]{2}-[0-9]{2}-[0-9]{2}'` finds
  things worth doing from a date on that do no harm if late. Never a candidate
  above tier 5; note the ones whose date has passed for the report.

Severity order when several hit: red default-branch CI, then security alerts,
then dated failures, then stalled PRs. Recommend the worst and stop.

## Tier 2 — keep the lights on

```sh
gh issue list --state open --limit 200 --json number,title,labels,milestone,createdAt,blocking,blockedBy \
  --jq '.[] | "\(.number)\t[\([.labels[].name]|join(","))]\t\(.milestone.title // "-")\t\(.milestone.dueOn // "")\t\(.createdAt[0:10])\tblocks:\([.blocking.nodes[]|select(.state=="OPEN")|.url|ltrimstr("https://github.com/")]|join(","))\tblocked-by:\([.blockedBy.nodes[]|select(.state=="OPEN")|.url|ltrimstr("https://github.com/")]|join(","))\t\(.title)"'
```

Never add `body` to that call. In this tier, fetch bodies only for suspected
defects and risks, via `gh issue view <n> --json body`.

A defect is an issue describing broken shipped behavior. Where the repo's label
set has a `bug` label (`gh label list --json name -q '.[].name'`), an issue without it is not a defect here, however
its text reads. Only where the repo has no `bug` label is it inferred from the
text (crash, error, wrong result, "worked before"). The gate for this tier: **a
real user hits it in normal use**. Cosmetic glitches, papercuts with a
workaround, and error paths the user only reaches once something else has
failed drop to tier 4, wrong state left behind or not — and when genuinely
unsure, so does the issue: the milestone wins ties.

A latent risk enters this tier too, `bug` label or not: an item stating that a
failure would lose what cannot be recreated (no backup or off-site copy, unique
data on one disk), or a dated failure tier 1 could not check. *(Untested — whether latent risks crowd out real
defects; confirm on a repo with both.)* Rank defects and latent risks together
by blast radius — for a risk, what would be lost — then age.

Below all of them, a pile of 3 or more open bot dependency bumps is one
candidate: land them with the bump skill this session lists for the repo, a
project skill over `/merge-bumps`. One or two open bumps are no candidate
at any tier. The standards bump never counts towards the pile.

## Tier 3 — declared focus

From the milestones on the issues above — that column is the whole set that
matters: a milestone with no open issue holds no candidate. Nearest `dueOn`
wins; one open milestone needs no due date; several with none is a question —
ask me which is current instead of guessing. Then read the winning milestone's
own description once — `gh api "repos/{owner}/{repo}/milestones?state=open" --jq
'.[] | "\(.title)\n\(.description)"'` — it states what the release promises,
and the report names which part of that promise the recommendation serves.

Rank by how much each issue unblocks: how many issues its
`blocks:` column lists, whether the blocked
issues are in the milestone or not, minus any whose work has already landed —
a milestone issue whose commits are in `git log` is done but unclosed, so say
so. Break ties on blast radius, then tier 4's cost of delay, then age; read the contenders'
bodies, not just their titles.

## Tier 4 — ranked backlog

Everything left, including the defects that failed the tier-2 gate. Rank:
cost of delay — items stating they worsen while waiting (a dated failure past
tier 1's window, drift that new work copies) or that their value accrues only
from the day they ship (history, metrics, backups: nothing to backfill), and an
open standards bump (tier 1), as the candidate "run `/audit-standards`" — then
defect over idea, then the one that unblocks more issues, then older first. "Cleaner" or "more consistent" alone is no
cost of delay. A blocker ranks at least as high as the best issue it blocks (one
in another repo ranks by the same rules, read with `gh issue view <n> --repo
<owner/repo>`), but its blocker count only breaks ties before age: unblocking
says how much an issue enables, not whether that matters. A standards bump is ranked without reading it. Shortlist at
most five of the others by title and age, read each with
`gh issue view <n> --json body,comments --jq '.body, .comments[].body'`
(a comment may show it half done), then rank those. Recommend the top.
*(Untested — whether accrual and drift crowd out tier-4 defects; confirm on
the first run they decide.)*

## Tier 5 — nothing to do

A `Due:` line whose date has passed is the pick here. Without one, say so plainly. If the backlog is sizeable but produced no candidate you would
defend, suggest `/groom`
and stop. Never invent work to have a recommendation.

## Before reporting a tier 3 or 4 pick

Check the other open issues, by title, for ones that set rules for code or
restructure it, and read those bodies; in tier 3, that means the issues outside
the milestone. Where the pick would add code such an issue then has to migrate
or rework, the issue is a runner-up even if the tier has enough candidates. Its
line names the part worth doing before the pick, or says why it can wait. This
is your judgment; the issue need not state it.

## Report

One line first: **start with X because Y (tier N)**. Then at most two
runners-up, one line each. Where a standards bump is open and is neither the
pick nor a runner-up, one closing line names it: `/audit-standards` is due
(PR #n). Each `Due:` line whose date has passed gets a closing line too: the
file and what to do. Then stop: do not begin the work — wait for my pick.
