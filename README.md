# meal-scheme

Shared weekly meal planner for a small household. Requirements: [docs/meal-scheme-business-requirements.md](docs/meal-scheme-business-requirements.md).

| Folder | Contents |
| --- | --- |
| `backend/` | ASP.NET Core Web API and its unit tests |
| `frontend/` | Single-page app (framework to be chosen) |
| `infra/` | Terraform for Azure and DNS, production only |
| `.github/workflows/` | CI/CD pipelines |
| `docs/` | Requirements and architecture decision records |

Run locally with `docker compose up --build` (copy `.env.example` to `.env` first). The API is then at http://localhost:8080, with its docs at http://localhost:8080/scalar.
