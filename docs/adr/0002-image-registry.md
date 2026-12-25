# 0002 Image registry

## Status

Accepted, 2026-12-25. A starting choice, to be revisited if one of the triggers below occurs.

## Context

The pipeline builds the `api` and `migrator` images (OPS-2, OPS-3), and Azure Container Apps pulls them ([0001](0001-api-hosting.md)). They need a registry. These requirements constrain it:

- **Cost**: free or lowest-cost tiers are a hard constraint.
- **SEC-5**: no secrets in source control, and the fewer long-lived credentials the better.
- **OPS-1**: Azure resources are defined in Terraform, with nothing set up by hand except one-time bootstrap.

The source repository is public.

## Decision

Both images are stored in GitHub Container Registry (`ghcr.io`) as public packages. The pipeline pushes them with the built-in `GITHUB_TOKEN`, and Container Apps pulls them without credentials.

## Consequences

Easier:

- No cost: GitHub Packages is free for public packages.
- No registry credentials to store or rotate, for pushing or for pulling.

Harder:

- Anyone can download the images, so nothing secret may ever be built into them. Configuration comes from the environment at runtime (SEC-5).
- New packages start private. Each one must be made public by hand once, which can't be undone. This counts as one-time bootstrap (OPS-1).
- Container Apps checks the registry each time a container starts, so a GitHub outage can block a cold start. AVL-1 accepts best-effort availability.

Follow-up work:

- CI/CD spec: push both images to `ghcr.io`, with `packages: write` permission only on the job that pushes.
- Bootstrap: make both packages public after the first push, before the first deploy.

Revisit this if the repository becomes private, if GitHub starts charging, or if registry outages cause real downtime. Switching means pushing to the new registry and changing the image address and pull access.

## Alternatives considered

- **Azure Container Registry, Basic**: private images, passwordless pulls through a managed identity, and everything in Terraform. It costs about $5 a month, and those advantages matter little while the source is public.
- **GitHub Container Registry with private packages**: Container Apps would need a long-lived personal access token that has to be stored and rotated.
