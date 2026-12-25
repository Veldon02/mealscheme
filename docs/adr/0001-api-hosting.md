# 0001 API hosting

## Status

Accepted, 2026-12-25.

## Context

The API needs a host on Azure. The requirements left the choice open between Azure Container Apps and Azure App Service. These requirements constrain it:

- **Cost**: free or lowest-cost tiers are a hard constraint. Scale-to-zero and a short cold start are acceptable (AVL-1).
- **OPS-1, OPS-2, OPS-4, OPS-6**: Terraform defines everything, the API ships as a Docker image, migrations run as their own deploy step, and the platform uses a health check.
- **SEC-3, SEC-4**: HTTPS only. Cookies are preferred over tokens in browser storage, which works best when the frontend and the API share the `mealscheme.com` domain. The API therefore needs a custom domain with a certificate.

Two people use the app, for a few minutes at a time.

## Decision

The API runs on Azure Container Apps, on the Consumption plan, with a minimum of zero replicas. It starts at the smallest size, 0.25 vCPU and 0.5 GiB, and is served from a subdomain of `mealscheme.com` with a free managed certificate.

## Consequences

Easier:

- Expected compute cost is zero. The monthly free grant (180,000 vCPU-seconds, 360,000 GiB-seconds and 2 million requests per subscription) covers about 200 running hours at this size, and nothing is charged at zero replicas.
- The existing `api` image can run as it is, and the `migrator` image can run as a manual Container Apps job (OPS-4).
- A shared domain keeps the cookie-based auth flow possible. That flow is still a separate open decision.

Harder:

- The first request after about five idle minutes waits for a cold start, and for Neon if it is asleep too. The time is not measured yet. If it becomes a problem, keeping one replica always on costs roughly $6 a month (West Europe prices, December 2026).
- Platform probes must use `/health/live`. Probing `/health/ready` would keep Neon awake.
- The DNS record in Cloudflare must be a CNAME straight to the app's generated domain, not proxied. If the domain ever gets a CAA record, it must allow `digicert.com`. Otherwise the certificate is not issued or renewed.
- Azure requires the app not to be stopped when the certificate renews. The documentation doesn't say whether scaled to zero is fine, so the first renewal must be checked.

Follow-up work:

- Choose the image registry: decided in [0002](0002-image-registry.md).
- Infra spec: the Container Apps environment, app, migration job, custom domain and certificate, HTTPS-only ingress, probes, a low maximum replica count to cap cost, and `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true` (SEC-4).
- Measure the cold start after the first deploy.

## Alternatives considered

- **App Service Basic B1 (Linux)**: no cold starts, but about $13 a month even when idle or stopped, to avoid something the requirements accept.
- **App Service Free F1**: no custom domain, so the API couldn't share a domain with the frontend. It is also limited to 60 CPU minutes a day.
