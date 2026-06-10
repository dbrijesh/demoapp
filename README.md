# SmartProject Hub

A full-stack project and resource tracker consisting of:

- **.NET 8 backend** — REST API (ASP.NET Core) backed by PostgreSQL
- **Angular frontend** — single-page application served by Nginx
- **Python Lambda** (`lambda-notifications/`) — SQS-triggered task-assignment email notifications
- **.NET Lambda** (`lambda-health-report/`) — EventBridge-scheduled weekly project health report

---

## Quick Start (Docker)

> Requires Docker Desktop (or Docker Engine + Compose plugin).

```bash
docker-compose up --build
```

| Service  | URL                         | Notes                          |
|----------|-----------------------------|--------------------------------|
| Frontend | http://localhost:4200       | Angular app                    |
| Backend  | http://localhost:5000       | ASP.NET Core API               |
| MailHog  | http://localhost:8025       | Captured emails (web UI)       |
| Postgres | localhost:5432              | DB `smartprojecthub`           |

Open **http://localhost:4200** in your browser once all containers are healthy.

To stop and remove containers:

```bash
docker-compose down
```

To also remove persisted volumes (database data, uploaded files):

```bash
docker-compose down -v
```

---

## Local Development Without Docker

### Backend (.NET 8)

```bash
cd backend
# Restore packages
dotnet restore

# Run in Development mode (uses in-memory DB and local SMTP by default)
dotnet run --project src/SmartProjectHub.Api
```

The API listens on `https://localhost:5001` / `http://localhost:5000` by default.

To point at a real PostgreSQL instance, set the connection string:

```bash
export ConnectionStrings__DefaultConnection="Host=localhost;Port=5432;Database=smartprojecthub;Username=postgres;Password=postgres"
export Features__UseInMemoryDatabase=false
dotnet run --project src/SmartProjectHub.Api
```

### Frontend (Angular)

```bash
cd frontend
npm install
npm start          # or: npx ng serve
```

The dev server starts on **http://localhost:4200** with hot-reload enabled.
API calls are proxied to `http://localhost:5000` via the Angular proxy config.

---

## Environment Variables Reference

### Backend

| Variable                          | Default / Example                                         | Description                                         |
|-----------------------------------|-----------------------------------------------------------|-----------------------------------------------------|
| `ASPNETCORE_ENVIRONMENT`          | `Production`                                              | Set to `Development` for verbose logging & Swagger  |
| `ConnectionStrings__DefaultConnection` | `Host=...;Database=smartprojecthub;...`              | PostgreSQL connection string                        |
| `Features__UseInMemoryDatabase`   | `false`                                                   | Use in-memory EF Core DB instead of Postgres        |
| `Features__UseLocalStorage`       | `false`                                                   | Store uploads locally instead of S3                 |
| `Features__UseDirectSmtp`         | `false`                                                   | Send emails via SMTP instead of SQS                 |
| `Smtp__Host`                      | `localhost`                                               | SMTP server hostname                                |
| `Smtp__Port`                      | `1025`                                                    | SMTP server port                                    |
| `Smtp__From`                      | `noreply@smartprojecthub.com`                             | Sender address                                      |
| `Smtp__Username`                  | _(empty)_                                                 | SMTP auth username (optional)                       |
| `Smtp__Password`                  | _(empty)_                                                 | SMTP auth password (optional)                       |
| `Smtp__UseSsl`                    | `false`                                                   | Enable SSL/TLS for SMTP                             |
| `Aws__Region`                     | `us-east-1`                                               | AWS region                                          |
| `Aws__SqsTaskNotificationsUrl`    | `https://sqs.us-east-1.amazonaws.com/...`                 | SQS queue URL for task notifications                |
| `S3__BucketName`                  | `smartprojecthub-uploads`                                 | S3 bucket for file uploads                          |
| `S3__LocalStoragePath`            | `/app/uploads`                                            | Local fallback path when `UseLocalStorage=true`     |

### Python Lambda — Task Assignment Notifications

| Variable         | Default                              | Description                                      |
|------------------|--------------------------------------|--------------------------------------------------|
| `SMTP_HOST`      | `localhost`                          | SMTP server hostname                             |
| `SMTP_PORT`      | `1025`                               | SMTP server port                                 |
| `SMTP_FROM`      | `noreply@smartprojecthub.com`        | Sender address                                   |
| `SMTP_USERNAME`  | _(empty — no auth)_                  | SMTP auth username                               |
| `SMTP_PASSWORD`  | _(empty)_                            | SMTP auth password                               |
| `SMTP_USE_SSL`   | `false`                              | Set `true` to use SMTP_SSL / enforce TLS         |

### .NET Lambda — Weekly Health Report

| Variable                  | Example                                        | Description                                      |
|---------------------------|------------------------------------------------|--------------------------------------------------|
| `DB_CONNECTION_STRING`    | `Host=...;Database=smartprojecthub;...`        | PostgreSQL connection string (Npgsql format)     |
| `SMTP_HOST`               | `email-smtp.us-east-1.amazonaws.com`           | SMTP server hostname                             |
| `SMTP_PORT`               | `587`                                          | SMTP server port                                 |
| `SMTP_FROM`               | `noreply@smartprojecthub.com`                  | Sender address                                   |
| `SMTP_USERNAME`           | _(SES SMTP username)_                          | SMTP auth username                               |
| `SMTP_PASSWORD`           | _(SES SMTP password)_                          | SMTP auth password                               |
| `SMTP_USE_SSL`            | `false`                                        | Set `true` for SMTP over SSL (port 465)          |
| `REPORT_RECIPIENT_EMAIL`  | `team-leads@company.com`                       | Recipient of the weekly digest                   |

---

## Lambda Deployment Notes

Both Lambdas are built and deployed independently from the main application.
There is no CDK/Terraform/CloudFormation in this repository.

### Python Lambda — Task Assignment Notifications

```bash
cd lambda-notifications

# Build the container image
docker build -t smartprojecthub-notifications .

# Tag and push to ECR (replace placeholders)
docker tag smartprojecthub-notifications \
    <account-id>.dkr.ecr.<region>.amazonaws.com/smartprojecthub-notifications:latest

aws ecr get-login-password --region <region> | \
    docker login --username AWS --password-stdin \
    <account-id>.dkr.ecr.<region>.amazonaws.com

docker push \
    <account-id>.dkr.ecr.<region>.amazonaws.com/smartprojecthub-notifications:latest

# Update the Lambda function to use the new image
aws lambda update-function-code \
    --function-name smartprojecthub-task-notifications \
    --image-uri <account-id>.dkr.ecr.<region>.amazonaws.com/smartprojecthub-notifications:latest
```

Required Lambda configuration:
- **Trigger**: SQS queue (task notifications queue)
- **Batch size**: 10 (recommended)
- **Report batch item failures**: enabled
- **Timeout**: 30 seconds
- **Memory**: 256 MB

### .NET Lambda — Weekly Health Report

```bash
cd lambda-health-report

# Build the container image
docker build -t smartprojecthub-health-report .

# Tag and push to ECR
docker tag smartprojecthub-health-report \
    <account-id>.dkr.ecr.<region>.amazonaws.com/smartprojecthub-health-report:latest

aws ecr get-login-password --region <region> | \
    docker login --username AWS --password-stdin \
    <account-id>.dkr.ecr.<region>.amazonaws.com

docker push \
    <account-id>.dkr.ecr.<region>.amazonaws.com/smartprojecthub-health-report:latest

# Update the Lambda function
aws lambda update-function-code \
    --function-name smartprojecthub-health-report \
    --image-uri <account-id>.dkr.ecr.<region>.amazonaws.com/smartprojecthub-health-report:latest
```

Required Lambda configuration:
- **Trigger**: EventBridge rule — `cron(0 7 ? * MON *)` (every Monday at 07:00 UTC)
- **Timeout**: 60 seconds
- **Memory**: 512 MB
- The Lambda's execution role needs network access to PostgreSQL (VPC configuration required if the database is inside a VPC)

### Local Testing with SAM (Python Lambda)

```bash
# Start MailHog first (or use the docker-compose stack)
docker-compose up mailhog -d

# Invoke the Lambda locally
sam local invoke \
    --env-vars env.json \
    --event tests/sqs-event.json \
    --docker-network allay_default
```

Example `env.json`:

```json
{
  "TaskNotificationFunction": {
    "SMTP_HOST": "mailhog",
    "SMTP_PORT": "1025",
    "SMTP_FROM": "noreply@smartprojecthub.com"
  }
}
```
