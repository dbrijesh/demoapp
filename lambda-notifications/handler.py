"""
SmartProject Hub — Task Assignment Notification Lambda
Triggered by SQS. Sends an HTML email for each TASK_ASSIGNED event.
"""
import json
import logging
import os
import smtplib
import ssl
from email.mime.multipart import MIMEMultipart
from email.mime.text import MIMEText
from datetime import datetime

logger = logging.getLogger()
logger.setLevel(logging.INFO)

# ---------------------------------------------------------------------------
# Environment variable helpers
# ---------------------------------------------------------------------------

SMTP_HOST = os.environ.get("SMTP_HOST", "localhost")
SMTP_PORT = int(os.environ.get("SMTP_PORT", "1025"))
SMTP_FROM = os.environ.get("SMTP_FROM", "noreply@smartprojecthub.com")
SMTP_USERNAME = os.environ.get("SMTP_USERNAME", "")
SMTP_PASSWORD = os.environ.get("SMTP_PASSWORD", "")
SMTP_USE_SSL = os.environ.get("SMTP_USE_SSL", "false").lower() == "true"

# ---------------------------------------------------------------------------
# HTML email template
# ---------------------------------------------------------------------------

HTML_TEMPLATE = """\
<!DOCTYPE html>
<html>
<head><style>
  body {{ font-family: Arial, sans-serif; margin: 0; padding: 0; background: #F4F6F9; }}
  .container {{ max-width: 600px; margin: 40px auto; background: white; border-radius: 4px; overflow: hidden; box-shadow: 0 2px 8px rgba(0,0,0,0.1); }}
  .header {{ background: #003087; padding: 24px 32px; }}
  .header h1 {{ color: white; margin: 0; font-size: 22px; }}
  .header p {{ color: rgba(255,255,255,0.8); margin: 4px 0 0; font-size: 14px; }}
  .body {{ padding: 32px; }}
  .greeting {{ font-size: 16px; color: #1A1A1A; margin-bottom: 24px; }}
  .task-card {{ background: #F4F6F9; border-left: 4px solid #003087; padding: 16px 20px; border-radius: 0 4px 4px 0; margin-bottom: 24px; }}
  .task-title {{ font-size: 18px; font-weight: 600; color: #1A1A1A; margin-bottom: 12px; }}
  .detail-row {{ display: flex; gap: 8px; margin-bottom: 8px; font-size: 14px; }}
  .detail-label {{ color: #6B7280; min-width: 90px; }}
  .detail-value {{ color: #1A1A1A; font-weight: 500; }}
  .priority-High {{ color: #D97706; }}
  .priority-Critical {{ color: #DC2626; }}
  .priority-Medium {{ color: #2563EB; }}
  .priority-Low {{ color: #6B7280; }}
  .btn {{ display: inline-block; background: #003087; color: white; padding: 10px 24px; text-decoration: none; border-radius: 4px; font-size: 14px; font-weight: 500; margin-top: 8px; }}
  .footer {{ padding: 16px 32px; background: #F4F6F9; border-top: 1px solid #E5E7EB; font-size: 12px; color: #6B7280; }}
</style></head>
<body>
  <div class="container">
    <div class="header">
      <h1>SmartProject Hub</h1>
      <p>Project &amp; Resource Tracker</p>
    </div>
    <div class="body">
      <p class="greeting">Hi {assignee_name},</p>
      <p style="color:#6B7280;font-size:14px;margin-bottom:20px;">
        <strong>{assigner_name}</strong> has assigned you a task in <strong>{project_name}</strong>.
      </p>
      <div class="task-card">
        <div class="task-title">{task_title}</div>
        <div class="detail-row"><span class="detail-label">Project:</span><span class="detail-value">{project_name}</span></div>
        <div class="detail-row"><span class="detail-label">Priority:</span><span class="detail-value priority-{priority}">{priority}</span></div>
        <div class="detail-row"><span class="detail-label">Due Date:</span><span class="detail-value">{due_date}</span></div>
      </div>
    </div>
    <div class="footer">&copy; 2025 SmartProject Hub &middot; You received this because a task was assigned to you.</div>
  </div>
</body>
</html>
"""


# ---------------------------------------------------------------------------
# Helpers
# ---------------------------------------------------------------------------

def _format_due_date(raw: str) -> str:
    """Convert ISO-8601 string to a human-readable date, e.g. 'Feb 15, 2025'."""
    try:
        dt = datetime.fromisoformat(raw.replace("Z", "+00:00"))
        return dt.strftime("%b %d, %Y")
    except Exception:
        return raw


def _build_html(payload: dict) -> str:
    """Render the HTML email from a task-assignment payload dict."""
    due_date = _format_due_date(payload.get("dueDate", ""))
    return HTML_TEMPLATE.format(
        assignee_name=payload.get("assigneeName", ""),
        assigner_name=payload.get("assignerName", ""),
        project_name=payload.get("projectName", ""),
        task_title=payload.get("taskTitle", ""),
        priority=payload.get("priority", ""),
        due_date=due_date,
    )


def _send_email(to_address: str, subject: str, html_body: str) -> None:
    """Send an HTML email via the configured SMTP server."""
    msg = MIMEMultipart("alternative")
    msg["Subject"] = subject
    msg["From"] = SMTP_FROM
    msg["To"] = to_address
    msg.attach(MIMEText(html_body, "html", "utf-8"))

    logger.info(
        "Connecting to SMTP server %s:%s (SSL=%s)", SMTP_HOST, SMTP_PORT, SMTP_USE_SSL
    )

    if SMTP_USE_SSL:
        context = ssl.create_default_context()
        smtp_cls = smtplib.SMTP_SSL(SMTP_HOST, SMTP_PORT, context=context)
    else:
        smtp_cls = smtplib.SMTP(SMTP_HOST, SMTP_PORT)

    with smtp_cls as server:
        if not SMTP_USE_SSL:
            # Upgrade to TLS if the server supports STARTTLS
            try:
                server.starttls()
                logger.info("STARTTLS negotiated successfully")
            except smtplib.SMTPNotSupportedError:
                logger.info("Server does not support STARTTLS — continuing in plain text")

        if SMTP_USERNAME:
            logger.info("Authenticating as %s", SMTP_USERNAME)
            server.login(SMTP_USERNAME, SMTP_PASSWORD)

        server.sendmail(SMTP_FROM, [to_address], msg.as_string())
        logger.info("Email delivered to %s", to_address)


# ---------------------------------------------------------------------------
# Lambda handler
# ---------------------------------------------------------------------------

def lambda_handler(event: dict, context) -> dict:
    """
    SQS-triggered Lambda handler.

    Processes every record in the batch and returns a batchItemFailures list
    so that only failed messages are re-queued rather than the whole batch.
    """
    logger.info("Received event with %d record(s)", len(event.get("Records", [])))

    batch_item_failures = []

    for record in event.get("Records", []):
        message_id = record.get("messageId", "<unknown>")
        try:
            logger.info("Processing SQS message %s", message_id)
            payload = json.loads(record["body"])

            event_type = payload.get("eventType")
            if event_type != "TASK_ASSIGNED":
                logger.warning(
                    "Skipping message %s — unsupported eventType: %s",
                    message_id,
                    event_type,
                )
                continue

            task_id = payload.get("taskId", "<unknown>")
            assignee_email = payload.get("assigneeEmail")
            assignee_name = payload.get("assigneeName", "")
            task_title = payload.get("taskTitle", "Untitled Task")
            project_name = payload.get("projectName", "")

            if not assignee_email:
                logger.error(
                    "Message %s is missing assigneeEmail — skipping", message_id
                )
                continue

            logger.info(
                "Sending task-assignment email for task '%s' (id=%s) to %s",
                task_title,
                task_id,
                assignee_email,
            )

            subject = (
                f"[SmartProject Hub] New Task Assigned: {task_title} — {project_name}"
            )
            html_body = _build_html(payload)
            _send_email(assignee_email, subject, html_body)

            logger.info(
                "Successfully processed message %s (taskId=%s, assignee=%s)",
                message_id,
                task_id,
                assignee_email,
            )

        except json.JSONDecodeError as exc:
            logger.error(
                "Failed to parse JSON body for message %s: %s", message_id, exc
            )
            batch_item_failures.append({"itemIdentifier": message_id})

        except smtplib.SMTPException as exc:
            logger.error(
                "SMTP error while processing message %s: %s", message_id, exc
            )
            batch_item_failures.append({"itemIdentifier": message_id})

        except Exception as exc:  # pylint: disable=broad-except
            logger.exception(
                "Unexpected error processing message %s: %s", message_id, exc
            )
            batch_item_failures.append({"itemIdentifier": message_id})

    logger.info(
        "Batch complete. Successes: %d, Failures: %d",
        len(event.get("Records", [])) - len(batch_item_failures),
        len(batch_item_failures),
    )

    return {"batchItemFailures": batch_item_failures}
