# Skill History

2026-12-12 · SimpleOptics · 1292 words · created
2026-12-18 · actions · 1292 words · retro minor: first release with per-action tags: LAST lookup found no tag, tag commands hard-code v<version>; consumer check has no case for a CI action (deferred)
2026-12-18 · actions · 1331 words · fix big: look up the last tag by the procedure's tag form, handle a first release, and name the tag <tag> throughout
2026-12-20 · claude-config · 1505 words · fix big: pick the bump by what the repo ships instead of always by the public API
2027-01-01 · devcontainer-features · 1505 words · retro minor: first release of a part skipped the check for a changed release workflow; the CI check listed mostly Dependabot runs; consumer check had no case for a devcontainer feature; red CI in a part not being released counts as a blocker (deferred)
2027-01-01 · devcontainer-features · 1579 words · fix big: on a first release, check the release workflow from the newest tag of any part; read CI from the check workflow alone and count unfinished runs; add a consumer check for anything that is neither library nor application
