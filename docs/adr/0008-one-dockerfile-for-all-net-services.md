# 0008. One Dockerfile for all .NET services

All six .NET images (five services and the gateway) are built from one file,
`docker/dotnet.Dockerfile`, which takes the project to build as build arguments. It restores from
project files only, so the slow restore step is cached, and it locks the shared NuGet cache mount
so parallel builds cannot corrupt it.

- Status: Accepted
- Date: 2026-12-15
- Decision log: D-08
- Deciders: lead agent (Claude Opus 5.5)

## Context

`docker compose up --build` builds six .NET images. They share the same base images, the same
build props, the same building-block projects and almost the same steps: restore, publish, copy to
a runtime image. Only the project path and the output assembly name differ.

Two practical problems shaped the file:

- `dotnet restore` downloads packages and is the slowest step. If the Dockerfile copies all source
  before restore, any code change invalidates the restore layer.
- Compose builds the six images in parallel. With a shared BuildKit cache mount for
  `/root/.nuget/packages`, two restores wrote the same package at the same time. Builds failed
  with `Could not find file ... .nupkg`.

## Options considered

### Option A: one Dockerfile per service

- Pros: each service can diverge (extra OS packages, different base image).
- Cons: six nearly identical files to keep in step; a fix such as the cache lock must be made six
  times.

### Option B: `dotnet publish /t:PublishContainer` (SDK container support)

- Pros: no Dockerfile at all; the SDK builds the image.
- Cons: needs the .NET SDK where the build runs. Compose's `build:` cannot use it directly, so
  `docker compose up --build` would need a separate script; against ADR 0002's one-command goal.

### Option C: one parameterised Dockerfile

- Pros: one place for build logic; compose passes `PROJECT` and `ASSEMBLY` per service.
- Cons: every service gets the same image layout; a service with special needs would need a second
  file or more arguments. The restore layer includes every project's `.csproj`, so adding a
  project invalidates the cache for all six images.

## Decision

Option C. Key points of `docker/dotnet.Dockerfile`:

1. `# syntax=docker/dockerfile:1.7-labs` enables `COPY --parents`.
2. Copy `global.json`, `Directory.Build.props`, `Directory.Packages.props` and
   `src/**/*.csproj` (keeping folder structure), then `dotnet restore "$PROJECT"`. This layer is
   reused until a project or props file changes.
3. Copy `src/` and `dotnet publish -c Release --no-restore -p:UseAppHost=false`.
4. Runtime stage `mcr.microsoft.com/dotnet/aspnet:10.0`, `ASPNETCORE_HTTP_PORTS=8080`,
   `USER $APP_UID` (the image's non-root `app` user), entry point `dotnet "$APP_ASSEMBLY"`.
5. Both `RUN` steps mount the NuGet cache with
   `--mount=type=cache,id=nuget,target=/root/.nuget/packages,sharing=locked`. `sharing=locked`
   makes parallel builds take turns on the cache, which fixed the corruption.

## Consequences

- Positive: a code change rebuilds from the `COPY src/` step; restore is skipped.
- Positive: containers run as a non-root user on an unprivileged port (8080).
- Negative / trade-offs: `sharing=locked` serialises the restore and publish steps across the six
  builds, so a cold build is slower than a fully parallel one. Correctness was worth more.
- Negative / trade-offs: depends on the `1.7-labs` Dockerfile frontend for `COPY --parents`.
- Negative / trade-offs: the image contains only `src/`; tests are not built or run in the image.

## Implementation

- [`docker/dotnet.Dockerfile`](../../docker/dotnet.Dockerfile).
- [`docker-compose.yml`](../../docker-compose.yml): each .NET service has
  `build.dockerfile: docker/dotnet.Dockerfile` and `args: PROJECT, ASSEMBLY`, for example
  `PROJECT: src/Services/Leaves/Alms.Leaves.Api/Alms.Leaves.Api.csproj`,
  `ASSEMBLY: Alms.Leaves.Api.dll`.
- [`.dockerignore`](../../.dockerignore) keeps `bin/`, `obj/` and other local files out of the
  build context.
- See it working: run `docker compose build` twice. The second run shows the restore step as
  `CACHED`.

```mermaid
flowchart TB
  props["COPY global.json, Directory.*.props"] --> csproj["COPY --parents src/**/*.csproj"]
  csproj --> restore["dotnet restore $PROJECT<br/>(NuGet cache, sharing=locked)"]
  restore --> src["COPY src/"]
  src --> publish["dotnet publish --no-restore"]
  publish --> runtime["aspnet:10.0, USER $APP_UID, port 8080"]
```

## Related

- [ADR 0002: Docker-only development](0002-docker-only-development.md)
- [ADR 0007: Central package management and version pinning](0007-central-package-management-and-version-pinning.md)
- [ADR 0013: Building with parallel AI agents](0013-building-with-parallel-ai-agents.md)
- [Deployment architecture](../architecture/deployment.md)
