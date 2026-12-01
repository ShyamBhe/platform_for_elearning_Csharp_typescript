# Courseway

Courseway is a learning management system (LMS). Students can find courses, enroll, view lessons, take quizzes, and track their progress. Instructors can create courses and their content. Administrators can manage users and view site statistics.

This README is written for people who are new to the project and to the tools it uses. It explains what the main parts do, how a request travels through the system, and how to run the app.

## What this project uses

| Part | Technology | In plain language |
|---|---|---|
| Frontend | React, TypeScript, Vite | The website shown in your browser |
| Backend | C#, ASP.NET Core (.NET 10) | The web API that applies application rules and returns data |
| Database | PostgreSQL 16 | Persistent storage for users, courses, lessons, quizzes, and progress |
| Data access | Entity Framework Core | Lets backend code work with database records through C# objects |
| Local and production runtime | Docker Compose | Starts and connects the app's separate services |
| Production web entry point | Caddy and nginx | Caddy provides HTTPS; nginx serves the site and forwards API requests |
| Hosting and automation | Azure VM and GitHub Actions | Runs the production containers and tests/deploys changes |

## How the application fits together

```text
Your browser
    │
    ├── requests website pages ──> nginx serves the React website
    │
    └── requests /api/... ───────> ASP.NET Core API
                                        │
                                        └── Entity Framework Core ──> PostgreSQL
```

In production, Caddy sits in front of nginx and provides HTTPS:

```text
Browser ──HTTPS──> Caddy ──> nginx ──> ASP.NET Core API ──> PostgreSQL
                            └─ serves the React website
```

For example, when a student opens the course catalog:

1. The browser loads the React app.
2. The React page requests `GET /api/courses`.
3. ASP.NET Core routes the request to `CoursesController`.
4. The controller asks Entity Framework Core to find published courses in PostgreSQL.
5. The API returns JSON, and React displays the courses.

## Project map

```text
backend/
  Courseway.Api/
    Controllers/       API endpoints grouped by feature
    Data/              Entity Framework Core database context
    Domain/            C# classes representing database records
    Dtos/              Request and response data shapes
    Infrastructure/    Settings, password/JWT helpers, startup and demo data
  Courseway.Tests/     Automated API tests
  Dockerfile           Instructions for building the API container

frontend/
  src/
    pages/             Website pages, such as Catalog, Learn, and Admin
    App.tsx             Browser routes and page-level access rules
    api.ts              Shared helper for calling the backend
    auth.tsx            Current sign-in state and login/register actions
    components.tsx      Shared UI, layout and protected-route components
    types.ts            TypeScript shapes for API data
  Dockerfile           Builds the website and packages it with nginx
  nginx.conf           Serves the website and forwards /api requests

infra/
  Caddyfile             Production HTTPS/reverse-proxy configuration
  azure/                Azure VM provisioning files

docker-compose.yml      Local development stack
docker-compose.prod.yml Production stack for the Azure VM
.github/workflows/      GitHub Actions for CI and deployment
```

## Backend

The backend is an ASP.NET Core Web API. An API is a program that accepts requests over HTTP and sends back data, usually as JSON.

The request-handling flow is:

1. **`Program.cs` starts the app.** It configures controllers, JSON naming, database access, authentication, CORS, and API documentation.
2. **Routing selects a controller action.** For example, `POST /api/auth/login` is handled by the `Login` action in `AuthController`.
3. **The controller applies the rules.** It checks request data, permissions, and any relevant account or course state.
4. **`AppDbContext` reads or saves records.** Entity Framework Core translates the C# data operations into database operations.
5. **A DTO shapes the response.** DTO means “Data Transfer Object”: a defined shape for data sent into or out of the API.
6. **The API returns a status and JSON.** The frontend uses that response to update the page.

Useful backend files:

- `backend/Courseway.Api/Program.cs` — application setup and middleware
- `backend/Courseway.Api/Controllers/` — API endpoints and feature rules
- `backend/Courseway.Api/Data/AppDbContext.cs` — database sets and relationships
- `backend/Courseway.Api/Domain/Entities.cs` — database entity classes
- `backend/Courseway.Api/Dtos/Requests.cs` and `Responses.cs` — API data contracts
- `backend/Courseway.Api/Infrastructure/Security.cs` — BCrypt password hashing and JWT creation

The API uses snake_case JSON, such as `full_name` and `access_token`, so it matches the frontend's TypeScript types.

### Main API areas

| Area | Example routes | What they do |
|---|---|---|
| Authentication | `POST /api/auth/register`, `POST /api/auth/verify-email`, `POST /api/auth/login`, `POST /api/auth/request-password-reset`, `POST /api/auth/reset-password` | Register, verify email, sign in, and reset a password |
| Courses | `GET /api/courses`, `POST /api/courses`, `POST /api/courses/{id}/enroll` | Browse, create, and enroll in courses |
| Course content | `/api/courses/{id}/modules`, `/api/modules/{id}`, `/api/lessons/{id}` | Manage modules and lessons |
| Quizzes | `/api/quizzes/{id}`, `/api/quizzes/{id}/attempts` | Read quizzes, submit answers, and see results |
| Progress | `/api/progress/me`, `/api/lessons/{id}/complete` | Read and update lesson completion |
| Account privacy | `GET /api/account/me/export`, `DELETE /api/account/me` | Export personal learning data or delete an eligible account |
| Administration | `/api/admin/stats`, `/api/admin/users` | View site statistics and manage users |
| Health | `GET /api/health`, `GET /api/health/ready` | Check API liveness and API/database readiness |

The interactive API reference is available at `/scalar` when the backend is running.

## Frontend

The frontend is a single-page application (SPA): the browser loads the app once, and React changes the visible page as the user navigates.

- `frontend/src/App.tsx` maps browser paths to pages.
- `frontend/src/pages/` contains the main screens.
- `frontend/src/api.ts` sends HTTP requests to the backend and attaches the JWT when one is saved.
- `frontend/src/auth.tsx` stores the current user state and provides login, registration, and logout actions.
- `frontend/src/components.tsx` contains shared pieces such as the page layout and route guards.

The frontend has route guards for convenience, but the backend also checks permissions. The backend checks are important because a user can make API requests without using the website.

## Database structure

The database contains ten main entity types. EF Core configuration is in `backend/Courseway.Api/Data/AppDbContext.cs`; the C# entity classes are in `backend/Courseway.Api/Domain/Entities.cs`.

| Entity/table | Stores |
|---|---|
| `users` | Email, name, password hash, role, and active status |
| `courses` | Course details, publication state, and instructor |
| `modules` | Ordered sections within courses |
| `lessons` | Reading or video content within modules |
| `enrollments` | Which users have enrolled in which courses |
| `lesson_progress` | Which lessons a user has completed |
| `quizzes` | Quiz title and pass mark for a course |
| `questions` | Questions belonging to a quiz |
| `choices` | Answer choices belonging to a question |
| `quiz_attempts` | A user's score and pass result for a quiz attempt |

In simple terms, a course contains modules, a module contains lessons, and a course may also contain quizzes. Enrollments connect users to courses. Progress and attempts record what a user has completed.

### Why PostgreSQL?

The project stores connected, structured records: users own courses, courses contain modules and quizzes, and quiz attempts and lesson progress belong to users. PostgreSQL is a relational database, so it fits this kind of data well. It supports relationships, foreign keys, unique constraints, and transactions that help keep related records consistent. It is also open source, widely used, and has a well-supported Entity Framework Core provider (`Npgsql`).

PostgreSQL is the database selected by this project; it is not the only database that could store LMS data. The normal local and production app configuration uses PostgreSQL. The automated API tests use temporary SQLite databases for convenience; SQLite is not a replacement for the app's PostgreSQL database.

### How the database is created

You do not need to create tables manually when using the local Docker setup. On the first run:

1. Docker Compose starts the `db` service using the PostgreSQL 16 image.
2. PostgreSQL reads `POSTGRES_USER`, `POSTGRES_PASSWORD`, and `POSTGRES_DB` from `docker-compose.yml`. For an empty data directory, it creates the `lms` database and `lms` user with the configured password.
3. Compose waits for PostgreSQL's health check (`pg_isready`) before starting the API.
4. The API reads `DATABASE_URL` and connects to the Compose service named `db`.
5. At startup, `DbInitializer` retries briefly in case PostgreSQL is still becoming available. It applies the committed EF Core migrations, which create the schema on a new database.
6. If no admin user exists, the API creates one using `FIRST_ADMIN_EMAIL` and `FIRST_ADMIN_PASSWORD`.
7. The optional `--seed-demo` command adds a sample instructor, course, lessons, and quiz. This is separate from schema creation.

The PostgreSQL data directory is mounted to a named Docker volume called `pgdata`. The volume survives normal container stops, restarts, and image rebuilds. This is persistence, not a backup.

The project now uses EF Core migrations for PostgreSQL. SQLite in automated tests continues to use `EnsureCreated` because the committed migrations are PostgreSQL-specific. The current initial migration is `20261201162059_InitialCreate`.

If you already have a PostgreSQL database created by the older `EnsureCreated` version, do not start the new API against it immediately: the initial migration would otherwise try to create tables that already exist. Back up the database, follow the legacy baseline procedure in [Database schema changes](#database-schema-changes), then deploy. New, empty databases need no manual schema setup.

## Sign-in and permissions

1. A user registers or enters existing credentials on the authentication page.
2. Registration stores a BCrypt password hash and requires email verification; login checks the password hash and account status.
3. After successful login, the backend returns a signed JWT access token and user details.
4. The frontend stores the token in browser `localStorage`.
5. Later API requests include the token as `Authorization: Bearer ...`.
6. The API validates the token and checks the user's current active status and role for protected operations.

There are three roles:

- **Student:** self-registration creates a student account. Students browse, enroll, learn, and take quizzes.
- **Instructor:** creates and manages their own courses and content.
- **Admin:** can manage any course and use the admin screens.

The first admin account is created during backend startup if no admin exists. Its email and password come from `FIRST_ADMIN_EMAIL` and `FIRST_ADMIN_PASSWORD`.

New self-registered accounts are not signed in immediately. They must verify their email using a link sent by SMTP before login succeeds. Verification links expire after 24 hours and password-reset links expire after 30 minutes; the database stores only hashes of these one-time tokens. Password-reset requests return the same general message whether or not an account exists.

The login endpoint and email-action endpoints are limited per source IP per minute by default; `AUTH_LOGIN_LIMIT_PER_MINUTE` controls the limit (five by default). By default, local Docker sends verification and reset messages to Mailpit at <http://localhost:8025>; Mailpit does not send real email. You can optionally configure local Gmail SMTP by following the instructions below. Production also requires a real SMTP provider.

## Get the project and run it locally

The quickest beginner-friendly way is Docker Compose. With this method, you do not need to install PostgreSQL, .NET, or Node.js just to run the whole app: Docker runs each part in its own container.

### 1. Install the prerequisites

Install:

- **Git**, to download the project.
- **Docker Desktop** on Windows or macOS, or Docker Engine plus the Docker Compose plugin on Linux. Start Docker before running the commands below.
- A terminal: Terminal on macOS/Linux, or PowerShell/Windows Terminal on Windows.

Check that Git and Docker are available:

```bash
git --version
docker --version
docker compose version
```

Docker Desktop includes Docker Compose. If a command says it cannot connect to Docker, open Docker Desktop and wait for it to finish starting.

### 2. Clone the repository

In a terminal, move to a folder where you want the source code, then clone and enter the repository:

```bash
git clone https://github.com/ShyamBhe/platform_for_elearning_Csharp_typescript.git
cd platform_for_elearning_Csharp_typescript
```

If you are using a private fork, replace the URL with your own repository URL. Run Compose commands from the folder containing `docker-compose.yml`.

### 3. Build and start the application

From the repository root, run:

```bash
docker compose up --build
```

What this command does:

- `docker compose` reads `docker-compose.yml` and starts the services it describes.
- `--build` builds the backend and frontend images from their Dockerfiles (and downloads the PostgreSQL image if needed).
- Compose creates a private network so the services can reach each other by service name, such as the API connecting to `db`.
- Compose starts PostgreSQL, waits for its health check, and then starts the API and frontend.

The first build downloads packages and may take a few minutes. Wait until the services have started without errors. Keep this terminal open while using the app; pressing **Ctrl+C** stops the foreground stack.

### 4. Open the project in your browser

- Website: <http://localhost:8080>
- API documentation: <http://localhost:8000/scalar>
- Local email inbox for verification/reset links: <http://localhost:8025>
- API health check: <http://localhost:8000/api/health>

The local Compose configuration creates an admin account:

- Email: `admin@example.com`
- Password: `ChangeMe123!`

These are development credentials only. Do not use them for a public deployment.

### 5. Add sample content and try the app

The database and admin account are created automatically, but the sample course is optional. To verify a new account during local development, open the Mailpit inbox at <http://localhost:8025> and click the verification link. For password resets, use the same inbox.

While the services are running, open a **second** terminal, go to the cloned repository folder, and run:

```bash
docker compose exec backend dotnet Courseway.Api.dll --seed-demo
```

This adds a sample Python course, instructor, lessons, and quiz if the demo instructor is not already present. The demo instructor account is:

- Email: `instructor@example.com`
- Password: `Instructor123!`

Refresh <http://localhost:8080> to see the sample course. You can register a student account, enroll in the course, open lessons, mark lessons complete, and take the quiz. You can also sign in as the instructor to explore course creation and editing.

### Optional: send local app emails to Gmail

You normally do not need this to test the application: Mailpit displays email locally without delivering it. If you specifically want verification/reset messages delivered to a real Gmail inbox, configure Gmail SMTP:

1. Enable **2-Step Verification** on the Google account that will send the messages.
2. Create an **App Password** in that Google account's security settings. Use an app password, not your normal Google password. Google may not offer App Passwords for some managed, restricted, or security-key-only accounts.
3. From the repository root, copy `.env.local.example` to `.env` if you do not already have a `.env` file:

   ```bash
   cp .env.local.example .env
   ```

   If `.env` already exists, do not overwrite it; instead copy the SMTP and `PUBLIC_APP_URL` entries from `.env.local.example` into it.
4. Edit `.env` and set `SMTP_USERNAME` and `SMTP_FROM_EMAIL` to your full Gmail address. Set `SMTP_PASSWORD` to the Google App Password (remove spaces if Google displays them grouped). Never share or commit this password. `.env` is ignored by Git.
5. Restart the backend so Compose passes the new environment settings into the container:

   ```bash
   docker compose up -d --force-recreate backend
   ```

6. Register using an email address you can access. The verification link should arrive at that recipient's inbox, subject to Gmail/provider delivery filtering.

With Gmail settings active, verification messages are sent to the recipient's real email inbox rather than appearing in Mailpit. The Mailpit service remains available but will not receive messages sent through Gmail. To return to Mailpit, remove the SMTP overrides from `.env` and recreate the backend. Compose defaults are SMTP host `mailpit`, port `1025`, and TLS disabled.

### 6. Stop, restart, or remove the app

Press **Ctrl+C** in the terminal running Compose to stop the foreground services. Or, from the repository root in another terminal, run:

```bash
docker compose down
```

This stops and removes the containers and network but preserves the `pgdata` database volume. Restart later with:

```bash
docker compose up
```

To rebuild after changing application source:

```bash
docker compose up --build
```

**Warning:** `docker compose down -v` also deletes named volumes, including `pgdata`, and therefore erases the local database and its users/courses. Only use it when you intentionally want to start with a completely empty database.

### Install requirements for development without Docker

You can run the app directly on your computer for hot reload and debugging, but then you need to install each runtime yourself:

- Git
- .NET 10 SDK
- Node.js 20+ (npm is included with Node.js)
- Docker, to run just the PostgreSQL database, or an equivalent local PostgreSQL 16 server

Clone the repository as shown above. From the repository root, start the database and local SMTP test inbox:

```bash
docker compose up db mailpit
```

In a second terminal, start the API:

```bash
cd backend/Courseway.Api
dotnet restore
dotnet watch
```

`dotnet restore` downloads the .NET package dependencies listed in the project file. `dotnet watch` builds and runs the API, watching for code changes. The API listens at `http://localhost:8000`.

In a third terminal, install frontend packages and start Vite:

```bash
cd frontend
npm ci
npm run dev
```

`npm ci` installs the exact frontend dependencies recorded in `package-lock.json`. `npm run dev` starts the Vite development server. Open <http://localhost:5173>; Vite forwards `/api` requests to the API at port 8000. Mailpit is available at <http://localhost:8025> when using its default local SMTP settings.

### Common first-run problems

- **Port already in use:** another program may already use port 8080, 8000, or 5432. Stop that program or adjust the published ports in `docker-compose.yml`.
- **Docker daemon unavailable:** open Docker Desktop and wait until it reports that Docker is running.
- **No sample course appears:** run the `--seed-demo` command above, then refresh the page.
- **Database connection error:** check that `db` is healthy with `docker compose ps` and inspect logs with `docker compose logs db backend`.
- **Need to start over:** `docker compose down -v` resets the database, but permanently deletes its local data.

## Why Docker is used in this project

Docker packages and runs software in containers. Docker Compose describes how multiple containers work together.

| Service | Docker's role |
|---|---|
| `db` | Runs PostgreSQL 16 with a persistent `pgdata` volume |
| `backend` | Builds the C# API with the .NET SDK, then runs it in a smaller ASP.NET runtime image |
| `frontend` | Builds the React/TypeScript app with Node, then serves the finished static files with nginx |
| `caddy` (production only) | Provides the public HTTPS entry point and forwards traffic to the frontend |

Docker is useful here because it:

- starts the database, API, and website together with one Compose command;
- avoids requiring matching PostgreSQL, .NET, and Node installations for the all-in-one local run;
- gives the API a stable database hostname (`db`) on the Compose network;
- separates services and their dependencies;
- makes the local setup similar to the containerized production deployment;
- provides a named database volume so data is not stored only in a disposable container.

Docker does not replace the application source code, Git, or the database itself. It runs the software and connects the services. PostgreSQL still stores the actual records, and the `pgdata` volume preserves them when the database container is replaced.

## Run the tests and build

The backend tests use a temporary SQLite database, so they do not need the PostgreSQL container. From the repository root:

```bash
dotnet test backend/Courseway.Tests
```

Build and type-check the frontend:

```bash
cd frontend
npm ci
npm run build
```

The frontend build runs the TypeScript compiler before creating the production website files.

## Configuration

For local Docker use, `docker-compose.yml` provides defaults automatically; its SMTP defaults point to Mailpit. To override local SMTP values, put them in the ignored `.env` file. `.env.local.example` is a Gmail-specific local template. For production, copy `.env.example` to `.env` on the server and replace the example values. Do not commit `.env` or share its secrets.

| Setting | Purpose |
|---|---|
| `DATABASE_URL` | How the API connects to PostgreSQL |
| `SECRET_KEY` | Secret used to sign JWTs; at least 32 characters |
| `CORS_ORIGINS` | Browser origins allowed to call the API |
| `FIRST_ADMIN_EMAIL` | Email for the initial admin account |
| `FIRST_ADMIN_PASSWORD` | Password for the initial admin account |
| `ACCESS_TOKEN_MINUTES` | JWT lifetime in minutes; defaults to 480 (8 hours) |
| `POSTGRES_PASSWORD` | Database password used by production Compose |
| `DOMAIN`, `PUBLIC_APP_URL` | Public hostname and base URL used in email links |
| `SMTP_HOST`, `SMTP_PORT` | SMTP server address and port |
| `SMTP_USERNAME`, `SMTP_PASSWORD` | Optional SMTP credentials, if required by the provider |
| `SMTP_FROM_EMAIL`, `SMTP_FROM_NAME` | Sender identity configured with the provider |
| `SMTP_USE_TLS` | Enable SMTP TLS; defaults to true |
| `AUTH_LOGIN_LIMIT_PER_MINUTE` | Login attempts allowed from one source IP per minute; defaults to 5 |

Generate a strong JWT signing secret with:

```bash
openssl rand -hex 32
```

Use unique, strong passwords and a private secret in a real deployment. The example credentials and secret configured in the local Compose file are intentionally for development, not production.

## Monitoring and operations

The API exposes `GET /api/health` for liveness (the process is responding) and `GET /api/health/ready` for readiness (the API can connect to PostgreSQL). The backend Docker health check queries the readiness endpoint.

Useful operator commands, run on the server from the repository folder:

```bash
docker compose -f docker-compose.prod.yml ps
docker compose -f docker-compose.prod.yml logs --since=1h backend db caddy
curl -fsS https://your-domain.example/api/health
curl -fsS https://your-domain.example/api/health/ready
```

Docker health checks and application logs are a starting point, not a complete alerting system. Configure an external uptime monitor for the HTTPS health URL and alerting/log retention in the hosting provider before relying on the service for real users. Avoid placing passwords, JWTs, verification links, or reset links in operational logs.

## Database backups

A Docker volume protects data from ordinary container replacement, but it is not a backup. The repository includes:

- `scripts/backup-postgres.sh` — creates a compressed PostgreSQL custom-format dump under `backups/` by default.
- `scripts/restore-postgres.sh` — restores a dump after an explicit `RESTORE` confirmation. Restoration is destructive to matching database objects; test it against a separate database before relying on it.

Take a manual backup from the project root:

```bash
bash scripts/backup-postgres.sh
```

For production, choose a protected backup location outside the repository, restrict access, encrypt backups at rest, and copy them off the VM. Set a retention policy and test restores regularly. For example, a daily 02:00 UTC cron entry can run the backup script:

```cron
0 2 * * * cd /home/azureuser/courseway && BACKUP_DIR=/var/backups/courseway bash scripts/backup-postgres.sh >> /var/log/courseway-backup.log 2>&1
```

Create `/var/backups/courseway` with restrictive permissions first and ensure the cron user can access Docker and the repository's `.env`. An external managed PostgreSQL service or backup provider may be preferable for production.

## Production deployment

Local development uses `docker-compose.yml`. Production uses `docker-compose.prod.yml`. On the production Docker network, Caddy is the only service with public ports (80 and 443); it forwards browser traffic to nginx, nginx serves the React website and proxies `/api` requests to ASP.NET Core, and the API connects to PostgreSQL. The API and database are not directly exposed in the production Compose configuration.

The deployment files in `infra/azure/` help create an Azure Linux VM and install Docker. The production deployment steps are:

1. Create an Azure VM and configure its network/firewall.
2. Clone the repository on the VM.
3. Create and fill in a private `.env` file.
4. Start the production stack with `docker compose -f docker-compose.prod.yml up -d --build`.
5. Point the `DOMAIN` at the VM so Caddy can serve the site with HTTPS.

GitHub Actions are configured in `.github/workflows/`:

- `ci.yml` runs backend tests, builds the frontend, and builds both application Docker images.
- `deploy.yml` can redeploy to the Azure VM after CI succeeds on `main`. It requires the `AZURE_VM_HOST`, `AZURE_VM_USER`, and `AZURE_VM_SSH_KEY` GitHub secrets and the repository already cloned at `~/courseway` on the VM.

## Database schema changes

PostgreSQL schema changes are tracked using EF Core migrations. The API applies pending migrations at startup. When changing the model:

1. Install the .NET 10 SDK and EF tool (`dotnet tool install --global dotnet-ef`).
2. From `backend/Courseway.Api`, create a migration such as `dotnet ef migrations add AddCourseDescription`.
3. Review the generated migration, especially any data-loss operations.
4. Test it against a disposable database and take a production backup before deployment.
5. Deploy the API; startup applies the pending migration.

### One-time baseline for an existing pre-migrations database

Only use this for a database created by the previous `EnsureCreated` version, where the application tables already exist and `__EFMigrationsHistory` does not. First create and verify a backup. Then stop the API during a maintenance window, run this script against the existing database, and deploy the migration-enabled version:

```bash
docker compose -f docker-compose.prod.yml stop backend
docker compose -f docker-compose.prod.yml exec -T db psql -U lms -d lms < scripts/baseline-existing-db.sql
docker compose -f docker-compose.prod.yml up -d --build
```

The script adds the new verification/reset columns and records the initial migration as already represented by the existing schema. Do not run it against a new/empty database or a database whose schema differs from the old application. Review and adapt it if the database was customized.

## Privacy basics

The `/privacy` page describes the application's account, learning, and instructor-content data at a high level. Signed-in users can visit **My data** to download a JSON export (including instructor-authored courses) or delete an eligible account. Account deletion removes related enrollments, lesson progress, and quiz attempts. Instructor accounts must contact an administrator to transfer or remove their courses first; an administrator cannot delete their own account.

The page is an implementation starting point, not legal advice or a complete privacy compliance program. Before public launch, the operator must add a real privacy contact, define retention and backup-expiry periods, disclose the configured email/video providers, review applicable legal requirements, and establish a process for requests that cannot be handled by the self-service tools.

## Notes before production use

- Configure and regularly test off-host database backups; a Docker volume is persistence, not a backup.
- Use private production secrets and change all example passwords.
- The frontend stores JWTs in `localStorage`; review the security implications before production use.
- Sanitize user-generated rich text before rendering it as HTML.
- Email verification and password reset require a functioning SMTP provider in production.
- Login rate limiting is in-process; add edge protection and consider a shared distributed limiter if the API is scaled to multiple instances.
- Direct video uploads are not currently included.
