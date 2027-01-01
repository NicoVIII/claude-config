#!/usr/bin/env bash
# The path merge-bumps names for its Gather step. See lib/dotnet-tool.sh
# for why the tools are reached this way, and not through `dotnet run`.
set -euo pipefail

here=$(dirname "${BASH_SOURCE[0]}")
exec "${here}/../../../lib/dotnet-tool.sh" "${here}/survey" "$@"
