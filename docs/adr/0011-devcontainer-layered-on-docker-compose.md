# 0011. Devcontainer layered on Docker Compose

- Status: Accepted
- Date: 2026-12-15
- Decision log: [D-11](../decision-log.md#platform-and-tooling)

## Context

A contributor needs a debugger, EF tools and Angular live reload without installing the SDKs on macOS. The runtime images contain published applications. Editing a source file does not rebuild those applications.

## Decision

[Dev Containers](../../.devcontainer/devcontainer.json) reads the [base stack](../../docker-compose.yml) and a [workspace override](../../.devcontainer/docker-compose.devcontainer.yml). It starts only SQL Server and a .NET 10 workspace with the Node 24 feature. The [setup script](../../.devcontainer/post-create.sh) restores the dependencies. Run [dev.sh](../../scripts/dev.sh) inside the workspace to start the gateway, the five APIs and Angular.

The workspace reaches SQL Server by its Compose service name. The six .NET processes share the workspace network namespace, so their HTTP addresses use localhost. In the runtime stack, localhost would refer to the calling container. Compose supplies service DNS names there.

```mermaid
flowchart LR
  subgraph dc["compose project alms-devcontainer"]
    ws["workspace<br/>dotnet:10.0 + Node 24<br/>dev.sh: 5 services, gateway, ng serve"]
    sql1[("sqlserver<br/>no host port")]
    ws --> sql1
  end
  subgraph full["compose project alms"]
    stack["web, gateway, 5 services"]
    sql2[("sqlserver<br/>host 1433")]
    stack --> sql2
  end
  vscode[VS Code on host] -->|"forwardPorts 4200, 5050, 5101-5105"| ws
```

## Alternatives

Maintaining a separate development stack would duplicate the SQL image, health check and storage configuration. Installing both SDKs on the host would break the original development constraint. Running every published container alongside its debug process would create two copies of each API and make it unclear which one handled a request.

## Consequences

The separate Compose project name isolates the database volume. An employee created in the runtime stack will not appear in the devcontainer database. The override clears SQL's published port and VS Code forwards the service port. Check the Ports panel for remapped local ports when both environments run.

Named volumes keep Linux Node packages and the NuGet cache off the bind mount. The host initialization command creates the ignored node_modules directory first because OrbStack failed to mount the nested volume when that directory was absent.

See the [devcontainer guide](../guides/devcontainer.md) and [deployment topology](../architecture/deployment.md).
