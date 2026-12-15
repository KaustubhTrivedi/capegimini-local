#!/usr/bin/env bash
set -euo pipefail

# Named volumes are created root-owned; hand them to the vscode user.
sudo chown -R "$(id -u):$(id -g)" frontend/node_modules "$HOME/.nuget"

dotnet tool restore          # dotnet-ef, pinned in .config/dotnet-tools.json
dotnet restore Alms.slnx
(cd frontend && npm ci)

echo
echo "Ready. Start everything with: ./scripts/dev.sh"
