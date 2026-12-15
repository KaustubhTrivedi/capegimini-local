# Documentation

Everything written about ALMS, grouped by what you want to do. If you only read three pages, read
the [architecture overview](architecture/overview.md), the [decision log](decision-log.md) and
[getting started](guides/getting-started.md).

## Understand the system

| Page | What it covers |
| --- | --- |
| [Architecture overview](architecture/overview.md) | The whole system on one page |
| [Services](architecture/services.md) | Each service and shared library: responsibility, data, endpoints, layers |
| [Request flow](architecture/request-flow.md) | What happens to a request, hop by hop, including 401/403 and errors |
| [Service communication](architecture/service-communication.md) | REST calls between services, token forwarding, System token, failures |
| [Data model](architecture/data-model.md) | Each database, its tables and its migrations |
| [Security](architecture/security.md) | Login, JWT, roles, manager rules, deferred work |
| [Deployment](architecture/deployment.md) | Containers, volumes, ports, devcontainer topology |

## Why it is built this way

| Page | What it covers |
| --- | --- |
| [Decision log](decision-log.md) | Every decision (D-01 to D-41) in order, with reasons and alternatives |
| [Architecture decision records](adr/README.md) | One record per major decision (0001 to 0027): context, options, consequences |

## Use the API

| Page | What it covers |
| --- | --- |
| [API overview](api/README.md) | Base URLs, authentication, conventions, endpoint index |
| [Errors](api/errors.md) | ProblemDetails responses and how the frontend shows them |
| [Identity](api/identity.md), [Employees](api/employees.md), [Projects](api/projects.md), [Attendance](api/attendance.md), [Leaves](api/leaves.md) | Every endpoint with roles, requests, responses and status codes |
| [Configuration](reference/configuration.md) | Every setting and environment variable, defaults and where they are set |
| [Project structure](reference/project-structure.md) | Repository tree, project references, naming conventions |

## Work on the code

| Page | What it covers |
| --- | --- |
| [Getting started](guides/getting-started.md) | Run the stack and take a five-minute tour |
| [Devcontainer](guides/devcontainer.md) | Develop inside the container, debug, ports |
| [Development workflow](guides/development-workflow.md) | Daily loop, branches, commits, review checklist |
| [Database and migrations](guides/database-and-migrations.md) | Connect to SQL Server, add and apply migrations |
| [Testing](guides/testing.md) | Test projects, how to run them, end-to-end checks |
| [Adding a feature](guides/adding-a-feature.md) | A worked example through every layer |
| [Troubleshooting](guides/troubleshooting.md) | Problems met while building this, with fixes |

## Use the application

| Page | What it covers |
| --- | --- |
| [User guide](user-guide/README.md) | Roles, signing in, navigation |
| [Admin](user-guide/admin.md), [Manager](user-guide/manager.md), [Employee](user-guide/employee.md) | Every screen for each role |

## Wiki

Open the [wiki home](wiki/Home.md) or [page list](wiki/_Sidebar.md). The Markdown files in this repository are the source of truth.

To publish to the [GitHub Wiki](https://github.com/KaustubhTrivedi/capegimini-local/wiki), save a first **Home** page there once to initialize its Git repository. From a clean checkout of main, run `./scripts/publish-wiki.sh`. The script updates matching pages, preserves unrelated pages and attachments, and skips the push when nothing changed. Remove retired pages manually after checking their links.
