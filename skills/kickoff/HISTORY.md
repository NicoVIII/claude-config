# Skill History

2026-09-13 · claude-config · 686 words · created
2026-09-13 · tcg-card-collector · 686 words · retro minor: first run: PR query pulled 8.4KB of check detail; deferred: latest-run-per-workflow ignores in-progress runs, green-and-unmerged PR criterion ranks stale bot bumps above shipped bugs
2026-09-13 · tcg-card-collector · 655 words · fix small: trim PR query to one conclusion set per PR; drop Untested paragraph the footer already covers
2026-09-13 · tcg-card-collector · 655 words · retro major: recommended a lone stale Dependabot bump as tier 1 over shipped bugs (user rejected); guessed on in-progress latest CI run — both deferred mechanisms from first retro recurred
2026-09-13 · tcg-card-collector · 701 words · fix big: bot bumps rank only as a pile of 3+ (not per PR, not as own PR); CI judged by latest completed run
2026-09-13 · tcg-card-collector · 701 words · retro minor: tier-4 pick hinged on unstated hard-vs-soft blocker weighting (deferred: blocker weighting in tier 4 ranking); ≤40-issue body fetch pulled 38.7KB and forced a re-fetch; milestones API fallback skipped as dead
2026-09-13 · tcg-card-collector · 714 words · fix big: issue bodies never fetched in bulk: defects via gh issue view, cross-references via a jq scan; drop dead milestones API fallback
2026-09-16 · tcg-card-collector · 714 words · retro minor: runner-up rule contradicted the stop-at-first-tier rule (forced reading lower tiers); deferred: non-CI workflow runs (Dependabot Updates) counted as red CI, tier-3 tie-break for mutually cross-referencing issues
2026-09-16 · tcg-card-collector · 728 words · fix small: runner-ups may read lower tiers when the winning tier has fewer than three candidates
2026-09-18 · tcg-card-collector · 728 words · retro minor: milestones API re-invoked for a due date the issue list already carries; tier-2 issue query still unprojected at 16.7KB; deferred: tier-2 gate is silent on error-path defects that do surface an error message
2026-09-18 · tcg-card-collector · 749 words · fix small: project the tier-2 issue list with a jq (16.7KB → 4.2KB) and carry dueOn in it; point tier 3 at that column instead of the milestones API
2026-09-18 · tcg-card-collector · 722 words · retro minor: tier-3 tie-break left no in-milestone edge (sole blocker #89 already landed) so ranking fell to unlogged severity judgement; tier-2 gate ambiguous on #51, an error path that warns and leaves wrong state; milestones API re-invoked one fix later for milestone enumeration, not a due date
2026-09-18 · tcg-card-collector · 779 words · fix big: tier 3 ranks on cross-references from any open issue minus landed work, then blast radius and age; tier-2 gate drops error paths whose trigger is itself a failure; milestone column stated as the whole relevant set
2026-09-20 · tcg-card-collector · 779 words · retro minor: tier-2 label clause ambiguous when repo has a bug label no open issue carries (two readings, different winners); milestones API re-invoked a third retro running, this time for the description; deferred: tier-3 body reads unbounded at 13.9KB, issue bodies overtaken by code they cite
2026-09-20 · tcg-card-collector · 851 words · fix big: the repo bug label, where it exists, is authoritative over issue text; tier 3 reads the winning milestone description and the report names the promise it serves
2026-09-23 · tcg-card-collector · 851 words · retro clean
2026-11-12 · claude-config · 851 words · retro minor: tier-4 cross-reference scan counted #8/#10 as unblocking #7 though both bodies call it related, not a dependency (blocker weighting, deferred 2026-09-13, recurred); outcome held on age
2026-11-12 · claude-config · 859 words · fix big: unblocking counted from GitHub's blocked-by relations (a blocks: column on the issue query), not a #n body scan; groom records prose-only dependencies as relations
2026-11-20 · Administration · 859 words · retro major: missed the repo backlog kept in docs (base-info §10 roadmap, pointed at from AGENTS.md); recommended oldest issue #19 by age until the user asked about untracked work
2026-11-20 · Administration · 981 words · fix big: an in-repo backlog that AGENTS.md/CLAUDE.md points at ranks in tiers 2 and 4 beside issues; footer restored after major retro
2026-11-20 · Administration · 981 words · retro minor: tier 4 ignored the roadmap's own "blocked on" link (Forgejo on OIDC), ranking OIDC by age alone; deferred: undated in-repo backlog items under age ranking, tier-4 same-age tie-break
2026-11-20 · Administration · 1015 words · fix big: in-repo list items count a dependency the list states outright ("blocked on"); issues still count only recorded relations
2026-11-28 · Administration · 1240 words · fix big: cost of delay ranks: dated failures (cert expiry, EOL, quota) in tier 1 when within 30 days, latent irreversible loss (no backup/redundancy) in tier 2 without a bug label, worsens-while-waiting above age in tier 4; only stated risks count
2026-11-28 · Administration · 1130 words · compacted: merged the stated-not-inferred rules (dependencies, risks) into one opening paragraph; cut justifying clauses and the read-only restatement in Report
2026-11-28 · Administration · 1130 words · retro minor: in-repo backlog gated on an AGENTS.md pointer (2026-11-20 fix) skipped base-info §10 after AGENTS.md was rewritten rules-only; outcome held, #89 still tier 2
2026-11-28 · Administration · 1142 words · fix big: in-repo backlog found by a git grep for roadmap/TODO/backlog headings, not gated on an AGENTS.md/CLAUDE.md pointer
2026-11-28 · Administration · 1142 words · retro minor: tier-1 bump pile named /merge-dependabot though the repo has its own deploy-bump skill (worked around); deferred: landed-but-open check scoped to tier-3 milestone issues (#89 merged, unmilestoned, still open)
2026-11-28 · Administration · 1081 words · fix big: tier-1 bump pile lands via the bump skill the session lists for the repo, a project skill over /merge-dependabot; footer removed at Usable
2026-11-29 · claude-config · 1135 words · fix big: tier 4 cost of delay adds value accruing only from ship day and drift that new work copies; tier 3 tie-break uses it between blast radius and age
