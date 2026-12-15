# 0021. Deferred security work and development secrets

The training stack uses public development defaults and browser storage. These choices leave security work open before any shared deployment.

- Status: Accepted (parts deferred)
- Date: 2026-12-15
- Decision log: D-25, D-26
- Deciders: project owner; lead agent (Claude Opus 5.5)

## Context

The owner deferred changes to token lifetime management, signing and browser storage. Local Compose startup also needs initial SQL, signing and administrator settings. A public repository cannot keep those values confidential.

## Options considered

### Option A: Complete deployment security first

Introduce managed keys, session controls and secure browser cookies now.

- Pros: Reduces exposure before the first deployment.
- Cons: Adds key distribution, session state and CSRF protection to the training setup.

### Option B: Limit current defaults to development

Keep local startup reproducible and document the outstanding work.

- Pros: A new developer can start an isolated stack quickly.
- Cons: Copying these settings to a shared host exposes known credentials.

## Decision

Keep the current development configuration. The owner deferred the token changes below. Treat all published defaults as public and replace them before any nonlocal use.

## Consequences

- Positive: Local setup needs no external secret provider.
- Negative / trade-offs: Logout removes a browser session but cannot invalidate a copied bearer token.

## Implementation

| Deferred work | Current risk | Intended fix |
| --- | --- | --- |
| Refresh tokens | An eight-hour access token gives a long exposure window. | Shorten access lifetimes and rotate refresh tokens on use. |
| Revocation | A role change or logout leaves an issued JWT usable until expiry. | Revoke sessions and check a revocation marker when immediate invalidation is required. |
| RS256 signing | All HS256 validators hold signing material. | Restrict private keys to trusted issuers, including a provision for System tokens. Distribute public verification keys. |
| HttpOnly cookies | Injected JavaScript can read `alms.session` from localStorage. | Use Secure, HttpOnly cookies with SameSite settings and CSRF checks. |
| Deployment secrets | The SQL administrator password, signing key and initial login defaults are public. | Supply unique secrets from protected deployment configuration and rotate exposed values. |

Trace [Compose](../../docker-compose.yml) overrides from [.env.example](../../.env.example) through `MSSQL_SA_PASSWORD`, `JWT_SIGNING_KEY` and `SEED_ADMIN_PASSWORD`. Compare [Identity development settings](../../src/Services/Identity/Alms.Identity.Api/appsettings.Development.json) and [browser session storage](../../frontend/src/app/core/auth.ts). Use a private `.env` for local overrides. Change existing accounts separately from seed settings.

## Related

[ADR 0019 — JWT role-based access control with defence in depth](0019-jwt-role-based-access-control-with-defence-in-depth.md) · [security](../architecture/security.md) · [configuration](../reference/configuration.md)
