# 0002. Docker-only development

The host machine needs only Docker and VS Code with the Dev Containers extension. The .NET SDK,
Node, SQL Server and every build step run in containers, either the full stack with
`docker compose up --build` or a devcontainer workspace for day-to-day coding.

- Status: Accepted
- Date: 2026-12-15
- Decision log: D-01
- Deciders: project owner (requirement); lead agent (Claude Opus 5.5) chose the two run modes

## Context

The project owner stated: "I do not want to install ASP.NET Core on my local machine; everything
should run in a devcontainer and with `docker compose up`." The host is a Mac on Apple Silicon
running Docker Desktop or OrbStack.

The system has seven runtime parts: SQL Server, five .NET services, the YARP gateway and the
Angular app. A developer needs two things from them:

1. Run the whole system as a user would see it (for demos, reviews and end-to-end checks).
2. Edit, build, debug and test code with fast feedback.

## Options considered

### Option A: install the .NET 10 SDK and Node 24 on the host

- Pros: fastest builds; IDE tooling works without extra setup.
- Cons: breaks the owner's requirement. Every developer must install matching versions; "works on
  my machine" problems.

### Option B: compose only

Run everything with `docker compose up --build` and rebuild images after every change.

- Pros: one command; exactly the deployed shape.
- Cons: a rebuild per change is slow (restore, publish, image layers). No debugger, no `ng serve`
  live reload.

### Option C: devcontainer only

- Pros: full SDK and debugger inside a container.
- Cons: no quick way to see the system as packaged images; reviewers without VS Code cannot run it.

### Option D: both, sharing one compose file

`docker-compose.yml` runs the full stack. The devcontainer layers an override file on top and
starts only a workspace container plus SQL Server.

- Pros: meets the requirement; one definition of SQL Server, connection strings and JWT settings;
  each mode suits its purpose.
- Cons: two ways to run means two sets of instructions; a change to configuration must work in
  both (environment variables in compose, `appsettings.Development.json` and the override in the
  devcontainer).

## Decision

Option D. Nothing but Docker and VS Code is installed on the host. Even scaffolding was done in
containers: `dotnet new`, `ng new` and `dotnet ef migrations add` ran inside
`mcr.microsoft.com/dotnet/sdk` and `node` images. The requirement came from the owner; the
two-mode setup was the lead agent's proposal.

## Consequences

- Positive: a new developer clones the repo and runs one command. Versions are pinned by the
  images, [`global.json`](../../global.json) and [`.config/dotnet-tools.json`](../../.config/dotnet-tools.json).
- Positive: the compose stack is what the end-to-end checks run against (ADR 0027).
- Negative / trade-offs: SQL Server runs under Rosetta emulation on Apple Silicon (ADR 0004), so
  first start is slow. File access through bind mounts on macOS is slower than native; named
  volumes for `node_modules` and the NuGet cache reduce this (ADR 0011).
- Negative / trade-offs: running `dotnet` outside the devcontainer needs a `docker run` wrapper,
  for example
  `docker run --rm -v "$PWD":/repo -w /repo mcr.microsoft.com/dotnet/sdk:10.0 dotnet test Alms.slnx`.

## Implementation

- Full stack: [`docker-compose.yml`](../../docker-compose.yml) (project name `alms`). Web on
  http://localhost:4200, gateway on http://localhost:5050, SQL Server on `localhost:1433`.
- Images: [`docker/dotnet.Dockerfile`](../../docker/dotnet.Dockerfile) for the six .NET images
  (ADR 0008) and [`frontend/Dockerfile`](../../frontend/Dockerfile) for the web image (ADR 0010).
- Devcontainer: [`.devcontainer/devcontainer.json`](../../.devcontainer/devcontainer.json) and
  [`.devcontainer/docker-compose.devcontainer.yml`](../../.devcontainer/docker-compose.devcontainer.yml)
  (ADR 0011).
- See it working: `docker compose up --build`, then open http://localhost:4200/status. All five
  services should show as healthy.

```mermaid
flowchart LR
  host["Host: Docker + VS Code only"]
  host --> compose["docker compose up --build<br/>(project alms)"]
  host --> dc["Dev Containers: Reopen in Container<br/>(project alms-devcontainer)"]
  compose --> stack["sqlserver, 5 services, gateway, web"]
  dc --> ws["workspace: .NET 10 SDK + Node 24"]
  dc --> sql["sqlserver"]
```

## Related

- [ADR 0004: SQL Server 2022 in a container](0004-sql-server-2022-in-a-container.md)
- [ADR 0008: One Dockerfile for all .NET services](0008-one-dockerfile-for-all-net-services.md)
- [ADR 0011: Devcontainer layered on Docker Compose](0011-devcontainer-layered-on-docker-compose.md)
- [Getting started](../guides/getting-started.md)
- [Deployment architecture](../architecture/deployment.md)
