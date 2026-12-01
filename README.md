# Courseway: a learning management system

React + TypeScript frontend, **C# / ASP.NET Core (.NET 10) backend**, PostgreSQL, Docker, deployed to a Linux VM on Microsoft Azure, with GitHub for version control and CI/CD.

| # | Requirement | Where it lives |
|---|---|---|
| 1 | Student registration and login | `Controllers/AuthController.cs`, `frontend/src/pages/AuthPage.tsx` (JWT, bcrypt) |
| 2 | Course listing and management | `CoursesController.cs`, `Catalog.tsx`, `Teach.tsx`, `CourseEditor.tsx` |
| 3 | Course content creation | `ContentController.cs` (modules and lessons), lesson editor in `CourseEditor.tsx` |
| 4 | Video and learning material pages | `Learn.tsx` (YouTube, Vimeo or .mp4 player, reading text, material link) |
| 5 | Quizzes and assessments | `QuizzesController.cs`, `QuizBuilder.tsx`, `QuizPage.tsx` (server-side grading) |
| 6 | Student progress tracking | `ProgressController.cs`, `MyLearning.tsx`, outline ticks in `Learn.tsx` |
| 7 | Admin dashboard | `AdminController.cs`, `Admin.tsx` |
| 8 | Azure deployment | `docker-compose.prod.yml`, `infra/`, `.github/workflows/` |

## Project layout

```
backend/
  Courseway.Api/          ASP.NET Core Web API
    Controllers/          one controller per feature area
    Domain/Entities.cs    the 10 database tables as C# classes
    Data/AppDbContext.cs  Entity Framework Core model (PostgreSQL)
    Dtos/                 request and response shapes (JSON is snake_case)
    Infrastructure/       settings, JWT, password hashing, startup, demo data
  Courseway.Tests/        xUnit end-to-end tests (in-memory host, throw-away SQLite)
  Dockerfile
frontend/                 React + TypeScript (Vite)
infra/                    Azure scripts and the Caddy config
```

## Roles

- **student**: every self-registered account. Browses, enrolls, learns, takes quizzes.
- **instructor**: creates and edits their own courses, lessons and quizzes.
- **admin**: everything an instructor can do on any course, plus the admin dashboard. The first admin is created at startup from `FIRST_ADMIN_EMAIL` / `FIRST_ADMIN_PASSWORD`, only if the database has no admin yet.

## Run it locally

Needs Docker.

```bash
docker compose down -v        # only if you ran the old Python version: its database layout differs
docker compose up --build
```

- App: http://localhost:8080
- API docs (Scalar): http://localhost:8000/scalar
- Admin login: `admin@example.com` / `ChangeMe123!`

Optional demo course and instructor (`instructor@example.com` / `Instructor123!`):

```bash
docker compose exec backend dotnet Courseway.Api.dll --seed-demo
```

### Without Docker (hot reload)

Needs the [.NET 10 SDK](https://dotnet.microsoft.com/download) and Node 20+.

```bash
docker compose up db                      # terminal 1: database
cd backend/Courseway.Api && dotnet watch  # terminal 2: API on http://localhost:8000 (Development settings)
cd frontend && npm install && npm run dev # terminal 3: UI on http://localhost:5173
```

### Tests

```bash
dotnet test backend/Courseway.Tests   # API tests, no PostgreSQL needed
cd frontend && npm run build          # type-checks and builds
```

## Configuration

The API reads the same environment variables the Compose files set:

| Variable | Meaning |
|---|---|
| `DATABASE_URL` | `postgresql+psycopg://user:pass@host:5432/db`, a plain Npgsql string (`Host=...;`), and `?sslmode=require` is understood (for Azure Database for PostgreSQL) |
| `SECRET_KEY` | JWT signing key, **at least 32 characters** (`openssl rand -hex 32`) |
| `CORS_ORIGINS` | comma-separated list of allowed browser origins |
| `FIRST_ADMIN_EMAIL`, `FIRST_ADMIN_PASSWORD` | the admin created on first start |
| `ACCESS_TOKEN_MINUTES` | token lifetime, default 480 |

## Database migrations

Tables are created from the model on first start. To switch to proper EF Core migrations:

```bash
dotnet tool install --global dotnet-ef
cd backend/Courseway.Api
dotnet ef migrations add InitialCreate
```

From then on the API applies pending migrations at startup. Start from an empty database when you adopt migrations (or baseline an existing one), because `EnsureCreated` and migrations do not mix.

## Architecture

```
Browser ──HTTPS──> Caddy (80/443, automatic Let's Encrypt certificate)
                     └─> nginx (serves the React build, proxies /api/*)
                            └─> ASP.NET Core (Kestrel, :8000)
                                   └─> PostgreSQL 16 (volume on the VM)
```

Only Caddy is published to the internet. The database and API are reachable only on the Docker network.

## Deploy to Azure

See `infra/azure/` and the steps below. Nothing in the deployment depends on the backend language.

1. **Push to GitHub.** CI (`ci.yml`) runs `dotnet test`, the frontend build and both Docker builds.
2. **Create the VM**, ideally one of the free-tier sizes (`Standard_B2ats_v2` or `Standard_B2pts_v2`). Those have 1 GB of RAM, so add a swap file (see below). `infra/azure/provision.sh` can create it from the CLI.
3. **First deploy on the VM:**
   ```bash
   git clone https://github.com/<you>/<repo>.git ~/courseway && cd ~/courseway
   cp .env.example .env && nano .env     # POSTGRES_PASSWORD, SECRET_KEY, admin password, DOMAIN
   docker compose -f docker-compose.prod.yml up -d --build
   ```
4. **Automatic deploys:** add the secrets `AZURE_VM_HOST`, `AZURE_VM_USER`, `AZURE_VM_SSH_KEY`; every push to `main` that passes CI then redeploys (`deploy.yml`).

Swap file for a 1 GB VM:

```bash
sudo fallocate -l 3G /swapfile && sudo chmod 600 /swapfile && sudo mkswap /swapfile && sudo swapon /swapfile
echo '/swapfile none swap sw 0 0' | sudo tee -a /etc/fstab
```

## Before you call it production

- **Backups.** The database lives in a Docker volume. Schedule `pg_dump`, or use Azure Database for PostgreSQL.
- **Migrations.** Adopt EF Core migrations (above) before your first schema change.
- **SSH.** Restrict port 22 to your own IP in the VM's network security group.
- **Secrets.** `.env` stays on the VM and out of git.
- **Tokens.** The JWT is kept in `localStorage` for simplicity. Sanitize any user-generated rich text, or move to httpOnly cookies.
- **Not included:** rate limiting on login, email verification, password reset and change-password screens, uploading your own video files.
