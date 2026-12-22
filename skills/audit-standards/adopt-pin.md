# Adopting the standards submodule

Read this when step 1 of `SKILL.md` finds the missing `docs/standards/` to be a gap. Adopting is part of the audit, not an issue: the pin says which version the repo was audited against, so only the run that audited can set it.

- **Propose it in the *pin* group:** `adopt docs/standards at <short sha>, with its AGENTS.md list and Dependabot entry`.
- **Apply it last,** in place of the pin move, as one commit with the subject and body step 6 gives the pin:
  1. `git submodule add https://github.com/NicoVIII/standards.git docs/standards`, then check out `$target` there.
  2. Add the list of applicable standards to `AGENTS.md`, as the standards README describes under *Using them in a repository*.
  3. Add the `gitsubmodule` ecosystem to the Dependabot config, if there is one.

*(Untested: no run has adopted the submodule yet.)*
