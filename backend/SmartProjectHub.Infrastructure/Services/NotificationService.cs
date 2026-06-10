using System.Net;
using System.Net.Mail;
using System.Text;
using System.Text.Json;
using Amazon.SQS;
using Amazon.SQS.Model;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SmartProjectHub.Core.Entities;
using SmartProjectHub.Core.Interfaces;

namespace SmartProjectHub.Infrastructure.Services;

public class NotificationService : INotificationService
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<NotificationService> _logger;
    private readonly IAmazonSQS? _sqsClient;
    private readonly bool _useDirectSmtp;

    public NotificationService(
        IConfiguration configuration,
        ILogger<NotificationService> logger,
        IAmazonSQS? sqsClient = null)
    {
        _configuration = configuration;
        _logger = logger;
        _sqsClient = sqsClient;
        _useDirectSmtp = configuration.GetValue<bool>("Features:UseDirectSmtp");
    }

    public async Task SendTaskAssignedNotificationAsync(ProjectTask task, User assignee, User? previousAssignee)
    {
        _logger.LogInformation("Sending task assigned notification for task {TaskId} to {AssigneeEmail}",
            task.Id, assignee.Email);

        try
        {
            if (_useDirectSmtp)
            {
                await SendSmtpEmailAsync(task, assignee);
            }
            else
            {
                await PublishToSqsAsync(task, assignee);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send task assigned notification for task {TaskId}", task.Id);
        }
    }

    private async Task SendSmtpEmailAsync(ProjectTask task, User assignee)
    {
        var smtpHost = _configuration["Smtp:Host"] ?? "localhost";
        var smtpPort = _configuration.GetValue<int>("Smtp:Port", 1025);
        var fromEmail = _configuration["Smtp:FromEmail"] ?? "noreply@smartprojecthub.com";
        var fromName = _configuration["Smtp:FromName"] ?? "SmartProject Hub";
        var username = _configuration["Smtp:Username"];
        var password = _configuration["Smtp:Password"];
        var enableSsl = _configuration.GetValue<bool>("Smtp:EnableSsl");

        using var smtpClient = new SmtpClient(smtpHost, smtpPort)
        {
            EnableSsl = enableSsl,
            DeliveryMethod = SmtpDeliveryMethod.Network
        };

        if (!string.IsNullOrEmpty(username) && !string.IsNullOrEmpty(password))
        {
            smtpClient.Credentials = new NetworkCredential(username, password);
        }

        var htmlBody = BuildEmailHtml(task, assignee);

        var mailMessage = new MailMessage
        {
            From = new MailAddress(fromEmail, fromName),
            Subject = $"[SmartProject Hub] You've been assigned: {task.Title}",
            Body = htmlBody,
            IsBodyHtml = true
        };
        mailMessage.To.Add(new MailAddress(assignee.Email, assignee.FullName));

        await smtpClient.SendMailAsync(mailMessage);
        _logger.LogInformation("Email sent to {AssigneeEmail} for task {TaskTitle}", assignee.Email, task.Title);
    }

    private async Task PublishToSqsAsync(ProjectTask task, User assignee)
    {
        if (_sqsClient == null)
        {
            _logger.LogWarning("SQS client is not configured. Skipping notification.");
            return;
        }

        var queueUrl = _configuration["Sqs:NotificationQueueUrl"];
        if (string.IsNullOrEmpty(queueUrl))
        {
            _logger.LogWarning("SQS queue URL is not configured. Skipping notification.");
            return;
        }

        var message = new
        {
            eventType = "TASK_ASSIGNED",
            taskId = task.Id.ToString(),
            taskTitle = task.Title,
            assigneeEmail = assignee.Email,
            assigneeName = assignee.FullName,
            projectName = task.Project?.Name ?? string.Empty,
            dueDate = task.DueDate?.ToString("yyyy-MM-ddTHH:mm:ssZ") ?? string.Empty
        };

        var messageBody = JsonSerializer.Serialize(message);

        var sendRequest = new SendMessageRequest
        {
            QueueUrl = queueUrl,
            MessageBody = messageBody,
            MessageAttributes = new Dictionary<string, MessageAttributeValue>
            {
                ["eventType"] = new MessageAttributeValue
                {
                    DataType = "String",
                    StringValue = "TASK_ASSIGNED"
                }
            }
        };

        await _sqsClient.SendMessageAsync(sendRequest);
        _logger.LogInformation("SQS message published for task {TaskId}", task.Id);
    }

    private static string BuildEmailHtml(ProjectTask task, User assignee)
    {
        var projectName = task.Project?.Name ?? "Unknown Project";
        var priorityColor = task.Priority.ToString() switch
        {
            "Critical" => "#dc2626",
            "High" => "#ea580c",
            "Medium" => "#d97706",
            "Low" => "#16a34a",
            _ => "#6b7280"
        };

        var dueDateText = task.DueDate.HasValue
            ? task.DueDate.Value.ToString("MMMM d, yyyy")
            : "No due date set";

        var sb = new StringBuilder();
        sb.AppendLine("<!DOCTYPE html>");
        sb.AppendLine("<html lang=\"en\">");
        sb.AppendLine("<head>");
        sb.AppendLine("  <meta charset=\"UTF-8\">");
        sb.AppendLine("  <meta name=\"viewport\" content=\"width=device-width, initial-scale=1.0\">");
        sb.AppendLine("  <title>Task Assignment</title>");
        sb.AppendLine("</head>");
        sb.AppendLine("<body style=\"margin:0;padding:0;background-color:#f3f4f6;font-family:Arial,sans-serif;\">");
        sb.AppendLine("  <table width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" style=\"background-color:#f3f4f6;padding:32px 0;\">");
        sb.AppendLine("    <tr>");
        sb.AppendLine("      <td align=\"center\">");
        sb.AppendLine("        <table width=\"600\" cellpadding=\"0\" cellspacing=\"0\" style=\"background-color:#ffffff;border-radius:8px;overflow:hidden;box-shadow:0 1px 3px rgba(0,0,0,0.1);\">");

        // Header
        sb.AppendLine("          <tr>");
        sb.AppendLine("            <td style=\"background-color:#1e3a5f;padding:24px 32px;\">");
        sb.AppendLine("              <table width=\"100%\" cellpadding=\"0\" cellspacing=\"0\">");
        sb.AppendLine("                <tr>");
        sb.AppendLine("                  <td>");
        sb.AppendLine("                    <span style=\"color:#ffffff;font-size:22px;font-weight:bold;letter-spacing:1px;\">SmartProject Hub</span>");
        sb.AppendLine("                  </td>");
        sb.AppendLine("                </tr>");
        sb.AppendLine("              </table>");
        sb.AppendLine("            </td>");
        sb.AppendLine("          </tr>");

        // Body
        sb.AppendLine("          <tr>");
        sb.AppendLine("            <td style=\"padding:32px;\">");
        sb.AppendLine($"              <h1 style=\"color:#1e3a5f;font-size:24px;margin:0 0 8px 0;\">You've been assigned a task</h1>");
        sb.AppendLine($"              <p style=\"color:#6b7280;font-size:14px;margin:0 0 24px 0;\">Hi {assignee.FirstName}, a new task has been assigned to you.</p>");

        // Task details card
        sb.AppendLine("              <table width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" style=\"background-color:#f9fafb;border:1px solid #e5e7eb;border-radius:8px;margin-bottom:24px;\">");
        sb.AppendLine("                <tr>");
        sb.AppendLine("                  <td style=\"padding:20px 24px;\">");
        sb.AppendLine($"                    <h2 style=\"color:#111827;font-size:18px;margin:0 0 16px 0;\">{EscapeHtml(task.Title)}</h2>");

        sb.AppendLine("                    <table width=\"100%\" cellpadding=\"0\" cellspacing=\"0\">");

        // Project row
        sb.AppendLine("                      <tr>");
        sb.AppendLine("                        <td style=\"padding:4px 0;width:120px;color:#6b7280;font-size:14px;\">Project</td>");
        sb.AppendLine($"                        <td style=\"padding:4px 0;color:#111827;font-size:14px;font-weight:600;\">{EscapeHtml(projectName)}</td>");
        sb.AppendLine("                      </tr>");

        // Priority row
        sb.AppendLine("                      <tr>");
        sb.AppendLine("                        <td style=\"padding:4px 0;color:#6b7280;font-size:14px;\">Priority</td>");
        sb.AppendLine($"                        <td style=\"padding:4px 0;\"><span style=\"background-color:{priorityColor};color:#ffffff;font-size:12px;font-weight:600;padding:2px 10px;border-radius:12px;\">{task.Priority}</span></td>");
        sb.AppendLine("                      </tr>");

        // Due date row
        sb.AppendLine("                      <tr>");
        sb.AppendLine("                        <td style=\"padding:4px 0;color:#6b7280;font-size:14px;\">Due Date</td>");
        sb.AppendLine($"                        <td style=\"padding:4px 0;color:#111827;font-size:14px;\">{dueDateText}</td>");
        sb.AppendLine("                      </tr>");

        sb.AppendLine("                    </table>");
        sb.AppendLine("                  </td>");
        sb.AppendLine("                </tr>");
        sb.AppendLine("              </table>");

        // CTA Button
        sb.AppendLine("              <table width=\"100%\" cellpadding=\"0\" cellspacing=\"0\">");
        sb.AppendLine("                <tr>");
        sb.AppendLine("                  <td align=\"center\" style=\"padding:8px 0 24px;\">");
        sb.AppendLine($"                    <a href=\"#\" style=\"background-color:#1e3a5f;color:#ffffff;text-decoration:none;font-size:16px;font-weight:600;padding:12px 32px;border-radius:6px;display:inline-block;\">View Task</a>");
        sb.AppendLine("                  </td>");
        sb.AppendLine("                </tr>");
        sb.AppendLine("              </table>");

        sb.AppendLine("            </td>");
        sb.AppendLine("          </tr>");

        // Footer
        sb.AppendLine("          <tr>");
        sb.AppendLine("            <td style=\"background-color:#f9fafb;border-top:1px solid #e5e7eb;padding:16px 32px;\">");
        sb.AppendLine("              <p style=\"color:#9ca3af;font-size:12px;margin:0;text-align:center;\">This is an automated notification from SmartProject Hub. Please do not reply to this email.</p>");
        sb.AppendLine("            </td>");
        sb.AppendLine("          </tr>");

        sb.AppendLine("        </table>");
        sb.AppendLine("      </td>");
        sb.AppendLine("    </tr>");
        sb.AppendLine("  </table>");
        sb.AppendLine("</body>");
        sb.AppendLine("</html>");

        return sb.ToString();
    }

    private static string EscapeHtml(string text)
    {
        return text
            .Replace("&", "&amp;")
            .Replace("<", "&lt;")
            .Replace(">", "&gt;")
            .Replace("\"", "&quot;")
            .Replace("'", "&#39;");
    }
}
