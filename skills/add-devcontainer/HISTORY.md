# Skill History

2026-07-30 · claude-config · 1452 words · created
2026-08-02 · claude-config · 1135 words · compacted: moved the registry probes into scripts/feature-probe.sh, cut motivation and the stop-and-report list the in-place rules already carried
2026-10-23 · scripts · 1135 words · retro minor: feature-probe --base dumped 32KB of tags; deferred: repo without check suite/CI, inventory mixing check vs runtime tools
2026-10-23 · scripts · 1139 words · fix small: feature-probe --base prints newest exact-version tag per distro (575 B instead of 32 KB)
2026-11-12 · claude-config · 1160 words · fix small: runs only when typed: disable-model-invocation keeps its description out of every session (no retro: standards session)
2026-11-12 · claude-config · 1295 words · fix big: CI takes its versions from devcontainer.json: native jobs plus a container job is the default and untested, all-in-container is the exception for hand-rolled installs (no retro: standards session)
2026-12-12 · SimpleOptics · 1380 words · fix big: a tool the repo's package manager installs stays pinned there and gets no feature, following the reworded Toolchain standard; from the audit-standards retro of 2026-12-12
2026-12-12 · SimpleOptics · 1470 words · fix big: native CI shape is no longer untested: versions read by a script that drops whole-line comments, shared through a composite action, as SimpleOptics does; from the audit-standards retro of 2026-12-12
2026-12-26 · claude-config · 1520 words · fix small: workflow template references actions by commit SHA, looked up when writing, as repo-setup asks (no retro: review of the claude-config audit)
2026-12-26 · claude-config · 1488 words · fix big: native CI reads versions with the read-versions action instead of a script written per repo, as repo-setup asks and gleam-libs does (no retro: review of the claude-config audit)
2027-01-01 · claude-config · 1608 words · fix big: puts a renovate comment above each pinned tool version (#34)
