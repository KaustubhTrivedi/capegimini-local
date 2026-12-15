#!/usr/bin/env bash
# Runs the gateway, all five services and `ng serve` inside the devcontainer.
# Ctrl+C stops everything. Logs are prefixed with the service name.
set -euo pipefail
cd "$(dirname "$0")/.."

trap 'trap - INT TERM EXIT; kill 0 2>/dev/null' INT TERM EXIT

dotnet build Alms.slnx --nologo -v quiet

run() {
  local name=$1; shift
  ("$@" 2>&1 | sed -u "s/^/[$name] /") &
}

for svc in Identity Employees Projects Attendance Leaves; do
  run "$svc" dotnet run --no-build --launch-profile http --project "src/Services/$svc/Alms.$svc.Api"
done
run Gateway dotnet run --no-build --launch-profile http --project src/Gateway/Alms.Gateway
run Web bash -c "cd frontend && npx ng serve"

echo "Web: http://localhost:4200   Gateway: http://localhost:5050"
wait
