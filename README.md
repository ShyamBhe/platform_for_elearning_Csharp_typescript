# Courseway: course management and learning platform

React + TypeScript frontend, C# / ASP.NET Core (.NET 10) backend, PostgreSQL, Docker, deployed to a Linux VM on Microsoft Azure, with GitHub for version control and CI/CD.

The database follows the reference model (10 tables: Students, Teachers, Categories, Courses, Cycles, CoursesPerCycle, TeachersPerCourse, Enrollments, Classes, Attendance). A few tables are added around it for what the model does not cover: login accounts, lessons and videos, quizzes and learning progress. See [Database](#database).

## How the platform works

1. An **admin** sets up the academy: categories, courses, cycles (study periods) and **offerings** (a course taught in a cycle), and creates **teacher** accounts and assigns them to offerings.
2. A **teacher** builds the course content (lessons with videos and materials, quizzes), schedules **classes** and records **attendance**, and follows the **roster** with each student's progress.
3. A **student** registers, browses offerings, **enrolls**, learns at their own pace (lessons, quizzes), sees the class schedule and tracks their progress. They can cancel and re-enroll.

| Role | How they get an account | What they can do |
|---|---|---|
| Visitor | none | Browse offerings and course pages |
| Student | registers (name, email, birth date, phone, password) | Enroll and cancel, lessons, quizzes, schedule, progress |
| Teacher | created by an admin | For courses they are assigned to: edit course page and content, quizzes, classes, attendance, roster |
| Admin | created at first start from `FIRST_ADMIN_EMAIL` / `FIRST_ADMIN_PASSWORD` | Everything: catalog, cycles, offerings, teachers, students, statistics, password resets |

A course that is not offered in any cycle is a draft: only admins and its teachers see it.

## Database

Core tables (exactly as drawn: names, columns, composite keys). Names are snake_case in PostgreSQL (`courses_per_cycle`, `student_id`).

```mermaid
erDiagram
  CATEGORIES ||--o{ COURSES : classifies
  COURSES ||--o{ COURSES_PER_CYCLE : offered
  CYCLES ||--o{ COURSES_PER_CYCLE : contains
  COURSES_PER_CYCLE ||--o{ TEACHERS_PER_COURSE : staffed
  TEACHERS ||--o{ TEACHERS_PER_COURSE : teaches
  COURSES_PER_CYCLE ||--o{ ENROLLMENTS : has
  STUDENTS ||--o{ ENROLLMENTS : enrolls
  COURSES_PER_CYCLE ||--o{ CLASSES : schedules
  TEACHERS ||--o{ CLASSES : gives
  CLASSES ||--o{ ATTENDANCE : records
  STUDENTS ||--o{ ATTENDANCE : attends
```

| Table | Primary key | Notes |
|---|---|---|
| `students` | `student_id` varchar(10) | name, email, birth_date, phone_no |
| `teachers` | `teacher_id` varchar(10) | name, email, phone_no |
| `categories` | `category_id` | description |
| `courses` | `course_id` | description (title), abstract, bibliography, `category_id` |
| `cycles` | `cycle_id` | description, cycle start and end, optional vacation start and end |
| `courses_per_cycle` | `course_id` + `cycle_id` | course start and end dates (must lie inside the cycle) |
| `teachers_per_course` | `course_id` + `cycle_id` + `teacher_id` | who teaches an offering |
| `enrollments` | `course_id` + `cycle_id` + `student_id` | enrollment_date, `cancelled`, cancellation_reason (cancelling is a flag, not a delete) |
| `classes` | `course_id` + `cycle_id` + `class_no` | teacher, title, date, start and end time |
| `attendance` | `course_id` + `cycle_id` + `class_no` + `student_id` | time_arrive, time_leave; a row means "present" |

Added around the core model:

| Table | Why |
|---|---|
| `users` | Login (email, password hash, role, active flag). `students.user_id` and `teachers.user_id` link a profile to its account. |
| `modules`, `lessons` | Learning content: video links, reading text, a material link (PDF, slides) per lesson. Content belongs to a **course**, so every cycle reuses it. |
| `quizzes`, `questions`, `choices`, `quiz_attempts` | Assessments, graded on the server. |
| `lesson_progress` | Which lessons a student completed. Progress is per student and course. |

Codes: `student_id` and `teacher_id` are generated (`S000001`, `T000001`). Course, category and cycle codes are typed by the admin (max 10 characters: letters, digits, `-`, `_`).

Deleting: a course with offerings, a cycle with offerings and a category with courses cannot be deleted (409). Deleting an offering removes its enrollments, classes and attendance. Deleting a course removes its content.

## Project layout

```
backend/
  Courseway.Api/          ASP.NET Core Web API
    Controllers/          Auth, Catalog, Enrollments, Teaching, Content, Quizzes, Admin
    Domain/Entities.cs    the tables as C# classes (core model first, extensions after)
    Data/AppDbContext.cs  Entity Framework Core mapping: keys, composite keys, relationships
    Dtos/                 request and response shapes (JSON is snake_case)
    Infrastructure/       settings, JWT, passwords, code generation, startup, demo data
  Courseway.Tests/        xUnit end-to-end tests (in-memory host, throw-away SQLite)
  Dockerfile
frontend/                 React + TypeScript (Vite)
infra/                    Azure scripts and the Caddy config
```

## Run it locally

Needs Docker.

```bash
docker compose up --build
```

- App: http://localhost:8080
- API docs (Scalar): http://localhost:8000/scalar
- Local email inbox (Mailpit): http://localhost:8025
- Admin login: `admin@example.com` / `ChangeMe123!`

Registration verification emails are captured by Mailpit and are not sent to real inboxes. Create a student account, open Mailpit at http://localhost:8025, open the verification message, and follow its link. The app allows sign-in after the link is verified.

Demo data (a teacher, the course PY101 "Python for Beginners" offered in the current cycle with lessons, a quiz and three classes):

```bash
docker compose exec backend dotnet Courseway.Api.dll --seed-demo
```

Demo teacher: `teacher@example.com` / `Teacher123!`. Do not seed a live site: that password is public.

### Try the whole flow (about 10 minutes)

1. Sign in as admin. **Admin → Courses and categories**: add a category and a course. **Cycles**: add a cycle. **Offerings and teachers**: offer the course in the cycle. **Teachers and students**: add a teacher, then assign them to the offering.
2. Sign in as the teacher (private window). **Teach**: add lessons and a quiz (Edit content), schedule a class (Classes and roster).
3. Register as a student (another private window). Enroll from the course page, complete a lesson, take the quiz.
4. As the teacher: open the class, **Attendance**, mark the student present. The **Roster** tab shows lessons, attendance and quiz results.
5. As the student: **My learning** shows progress, classes attended and the schedule. As admin: **Overview** shows the totals.

### Without Docker (hot reload)

Needs the [.NET 10 SDK](https://dotnet.microsoft.com/download) and Node 20+.

```bash
docker compose up db mailpit              # terminal 1: database and local email inbox
cd backend/Courseway.Api && SMTP_HOST=localhost SMTP_PORT=1025 SMTP_FROM_EMAIL=noreply@courseway.local PUBLIC_APP_URL=http://localhost:5173 dotnet watch  # terminal 2: API
cd frontend && npm install && npm run dev # terminal 3: UI on http://localhost:5173
```

With hot reload, open Mailpit at http://localhost:8025. Verification links point back to the Vite app on port 5173.

### Send local app emails to a real inbox

By default, Docker sends email to Mailpit at http://localhost:8025 instead of delivering it externally. To use Gmail locally, edit the ignored root `.env` file with the settings from `.env.local.example` and replace the username and password placeholders. For Gmail, use a Google App Password (requires 2-Step Verification), not your normal account password. Then recreate the backend with `docker compose up -d --force-recreate backend`.

For another SMTP provider, set `SMTP_HOST`, `SMTP_PORT`, `SMTP_USERNAME`, `SMTP_PASSWORD`, `SMTP_FROM_EMAIL`, and `SMTP_USE_TLS` in `.env`. Keep `.env` private and never commit real credentials. `PUBLIC_APP_URL` controls the reset and verification links; for local Docker it should remain `http://localhost:8080`.

### Tests

```bash
dotnet test backend/Courseway.Tests   # API tests, no PostgreSQL needed
cd frontend && npm run build          # type-checks and builds
```

## Configuration

| Variable | Meaning |
|---|---|
| `DATABASE_URL` | `postgresql+psycopg://user:pass@host:5432/db`, a plain Npgsql string (`Host=...;`); `?sslmode=require` is understood (Azure Database for PostgreSQL) |
| `SECRET_KEY` | JWT signing key, **at least 32 characters** (`openssl rand -hex 32`) |
| `CORS_ORIGINS` | comma-separated list of allowed browser origins |
| `FIRST_ADMIN_EMAIL`, `FIRST_ADMIN_PASSWORD` | the admin created on first start, only if no admin exists |
| `ACCESS_TOKEN_MINUTES` | token lifetime, default 480 |

## Database migrations

Tables are created from the model on first start (`EnsureCreated`). It never changes existing tables, so before your first schema change adopt EF Core migrations:

```bash
dotnet tool install --global dotnet-ef
cd backend/Courseway.Api && dotnet ef migrations add InitialCreate
```

From then on the API applies pending migrations at startup. Start from an empty database when you adopt them.

## Architecture

```
Browser ──HTTPS──> Caddy (80/443, automatic Let's Encrypt certificate)
                     └─> nginx (serves the React build, proxies /api/*)
                            └─> ASP.NET Core (Kestrel, :8000)
                                   └─> PostgreSQL 16 (volume on the VM)
```

Only Caddy is published to the internet. The database and API are reachable only on the Docker network.

## Deploy to Azure

1. Push to GitHub. CI (`ci.yml`) runs `dotnet test`, the frontend build and both Docker builds.
2. Create the VM (free-tier `Standard_B2ats_v2` or `Standard_B2pts_v2` have 1 GB of RAM, so add swap, see below) with `infra/azure/provision.sh` or in the portal.
3. First deploy on the VM:
   ```bash
   git clone https://github.com/<you>/<repo>.git ~/courseway && cd ~/courseway
   cp .env.example .env && nano .env     # POSTGRES_PASSWORD, SECRET_KEY, admin password, DOMAIN
   docker compose -f docker-compose.prod.yml up -d --build
   ```
4. Automatic deploys: add the secrets `AZURE_VM_HOST`, `AZURE_VM_USER`, `AZURE_VM_SSH_KEY`; every push to `main` that passes CI redeploys (`deploy.yml`).

Swap file for a 1 GB VM:

```bash
sudo fallocate -l 3G /swapfile && sudo chmod 600 /swapfile && sudo mkswap /swapfile && sudo swapon /swapfile
echo '/swapfile none swap sw 0 0' | sudo tee -a /etc/fstab
```

## Troubleshooting

| Symptom | Cause and fix |
|---|---|
| `Cannot load library libgssapi_krb5.so.2` in the backend log | Harmless. The PostgreSQL driver looks for an optional Kerberos library. Password login does not need it. |
| Warnings about `DataProtection` keys or `HTTP_PORTS` at startup | Harmless. The app does not use cookies, and the Dockerfile sets the port on purpose. |
| `password authentication failed for user "lms"` | The database volume was created earlier with a different password. `docker compose down -v` deletes the volume (and all local data), then start again. |
| Tables or columns missing after upgrading from an older version | `EnsureCreated` never changes existing tables. `docker compose down -v` on your machine, or add EF Core migrations. |
| `SECRET_KEY must be set and at least 32 characters` | Set a longer key (`openssl rand -hex 32`). |
| The admin password in `.env` has no effect | The admin is created once, when the database has no admin yet. Use **Admin → Teachers and students → Set password**. |
| A page shows a red error or the API returns 500 | `docker compose logs backend \| tail -50` shows the cause. |

## Before you call it production

- **Backups.** The database lives in a Docker volume. Schedule `pg_dump`, or use Azure Database for PostgreSQL.
- **Migrations.** Adopt EF Core migrations (above) before your first schema change.
- **SSH.** Restrict port 22 to your own IP in the VM's network security group.
- **Secrets.** `.env` stays on the VM and out of git.
- **Tokens.** The JWT is kept in `localStorage` for simplicity. Move to httpOnly cookies if you add user-generated rich text.
- **Not included yet:** email-based password reset and verification, login rate limiting, file uploads (videos and materials are links), certificates, notifications.

# Sales guide (internal)
 
Not for clients. This is the private half of the product story; the client-facing part is the README.
 
## One sentence
 
> "Courseway is an online platform to run your courses: you publish courses for each term, students sign up and learn online, teachers run classes and take attendance, and you see everything in one dashboard."
 
Sell the outcome, not the stack. Keep the technology answer to two sentences unless asked.
 
## 10-minute demo
 
Use the seeded course "Python for Beginners" and three browser windows. Practise it twice.
 
1. **Admin:** show the dashboard, offer a course in a cycle, assign a teacher.
2. **Teacher:** show lessons, a quiz and a scheduled class; mark attendance.
3. **Student:** register, enroll, finish a lesson, take the quiz, open My learning.
4. **Back to admin:** the numbers have updated.
 
Close with: "What would you change in this for your academy?" Their answers become your proposal.
 
## Be plain about scope
 
Show the "Included" and "Not included yet" table from the README. Agree in writing what "done" means, for example: an admin can create an offering, a student can enroll, a teacher can mark attendance.
 
## Pricing structures (fill in your own numbers)
 
- **Setup fee:** configuration, deployment, training.
- **Monthly fee:** hosting, updates, support. Check current Azure prices; new accounts have a 12-month free tier for some services, after which normal rates apply.
- **Paid extras:** each "not included yet" item priced separately.
- Decide up front who owns the code and who owns the Azure subscription. The cleanest option is the client owning the subscription with you as administrator.
 
## Questions clients ask
 
- **"Why not Moodle or Teachable?"** Those are broader, heavier to set up and generic. Courseway is built around how a school runs courses (terms, classes, attendance) together with online material. It is tailored, simple, and you control it.
- **"Is it secure?"** Passwords are stored hashed, every action is permission-checked on the server, and the connection is encrypted. Do not claim certifications.
- **"What if you disappear?"** The code is standard, documented and under your control, so another developer can take over.
- **"Can it grow?"** It is comfortable for a school-sized audience on one server. Larger scale needs more infrastructure, which is planned and quoted separately.
 
## Finish before you sell
 
1. Deploy to Azure and check it over HTTPS.
2. Confirm the automated tests pass: `dotnet test backend/Courseway.Tests`.
3. Add database backups and restrict SSH to your own IP.
4. Add email password reset, or tell clients the admin resets passwords manually.
5. Add a privacy policy and terms page, especially for users in the EU.
6. Test with a real teacher and a few real students, and fix what they find.