---
paths:
  - "infra/**"
  - ".github/workflows/**"
---

# Infra and pipeline rules

- Every Azure resource and DNS record is in Terraform (OPS-1). If something needs a portal click, it is a one-time bootstrap step and gets written down in `infra/README.md`.
- Use the free or lowest-cost tier; say so in the PR when a resource costs money.
- Secrets come from Key Vault or the platform secret store at deploy time, never from `*.tfvars` in git or workflow files (SEC-5). Only `*.tfvars.example` is committed.
- There is one production environment and no staging (OPS-3), so `terraform apply` runs only in the pipeline on merge to main.
- Pull request pipeline: build, lint, test, dependency scan, with high or critical findings blocking the merge (OPS-3, SEC-9, TEST-5). It should call `scripts/check.sh` so local and CI checks match.
