#!/usr/bin/env bash
# The path add-devcontainer names for its registry probe. See
# tools/dotnet-tool.sh for why the tools are reached this way, and not through
# `dotnet run`.
set -euo pipefail

here=$(dirname "${BASH_SOURCE[0]}")
exec "${here}/../../../tools/dotnet-tool.sh" "${here}/feature-probe" "$@"
