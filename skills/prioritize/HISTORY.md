# Skill History

2026-07-30 · claude-config · 504 words · created
2026-08-02 · claude-config · 504 words · retro minor: Shortlist floor of 5 forced a padded item the Rank rules disqualify; also unpatched: drill-down scoped per-repo while the root cause spanned repos, and failing-log.sh emitted raw ANSI
2026-08-02 · claude-config · 505 words · fix small: Drop the shortlist floor and cap at 5, so the length bound stops contradicting "No padding"
2026-08-23 · claude-config · 505 words · retro minor: CI column printed blank for an in-progress run, since gather tests conclusion for null while gh sends ""; also unpatched: ALERTS gives severities but no package, so ranking an alert needs an undocumented gh api drill-down
2026-08-23 · claude-config · 505 words · fix small: Treat an empty conclusion as in-progress so the CI column stops going blank, and drop gh log timestamps and the unresolved step column from the drill-down
2026-08-23 · claude-config · 518 words · fix small: Scope the description to cross-repo and read-only, so the new groom skill wins the single-repo backlog trigger
2026-12-11 · claude-config · 619 words · retro minor: failing-log kept only the generic "Execution failed!" lines, so a pnpm lockfile blocker on a security PR read as "couldn't tell"; also unpatched: drill-down triggers miss a single failing PR whose ranking turns on its cause
2026-12-11 · claude-config · 565 words · fix big: gather raises an ATTENTION row per repo with high/critical alerts, naming packages and any open PR that bumps one; failing-log keeps 8 lines of lead-in before each match so a cause without "error" survives
2026-12-12 · claude-config · 656 words · fix big: gather adds a FOUNDATION block spreading open foundation issues across repos by scope label (standards#15); Present states it in one line, not a weight
2026-12-27 · claude-config · 656 words · retro minor: Renovate dependency dashboards surfaced as UNANSWERED issues, which Rank reads as people waiting; also unpatched: the quiet-day repo pick by PUSHED has no tie-break when several repos share the newest date
2026-12-27 · claude-config · 656 words · fix small: gather keeps bot-opened issues out of ATTENTION, so a dependency dashboard is only counted
2027-01-02 · claude-config · 667 words · fix: searches pushed default branches for Due: lines and names the passed ones in one line, never ranked
