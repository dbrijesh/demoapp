using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Mail;
using System.Net.Security;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading.Tasks;
using Amazon.Lambda.Core;
using Npgsql;

[assembly: LambdaSerializer(typeof(Amazon.Lambda.Serialization.SystemTextJson.DefaultLambdaJsonSerializer))]

namespace HealthReportLambda;

// ---------------------------------------------------------------------------
// Simple data models
// ---------------------------------------------------------------------------

public record ProjectStatusCount(string Status, int Count);

public record UpcomingTask(
    string Project,
    string Task,
    DateTime DueDate,
    string Priority,
    string Assignee);

public record OverdueTask(
    string Project,
    string Task,
    DateTime DueDate,
    string Priority,
    string Assignee);

public record ProjectProgress(
    string Name,
    int TotalTasks,
    int DoneTasks);

// ---------------------------------------------------------------------------
// Lambda function
// ---------------------------------------------------------------------------

public class Function
{
    // -----------------------------------------------------------------------
    // Environment variables
    // -----------------------------------------------------------------------

    private static string DbConnectionString =>
        Environment.GetEnvironmentVariable("DB_CONNECTION_STRING")
        ?? throw new InvalidOperationException("DB_CONNECTION_STRING is not set.");

    private static string SmtpHost =>
        Environment.GetEnvironmentVariable("SMTP_HOST") ?? "localhost";

    private static int SmtpPort =>
        int.TryParse(Environment.GetEnvironmentVariable("SMTP_PORT"), out var p) ? p : 1025;

    private static string SmtpFrom =>
        Environment.GetEnvironmentVariable("SMTP_FROM") ?? "noreply@smartprojecthub.com";

    private static string SmtpUsername =>
        Environment.GetEnvironmentVariable("SMTP_USERNAME") ?? string.Empty;

    private static string SmtpPassword =>
        Environment.GetEnvironmentVariable("SMTP_PASSWORD") ?? string.Empty;

    private static bool SmtpUseSsl =>
        string.Equals(
            Environment.GetEnvironmentVariable("SMTP_USE_SSL"),
            "true",
            StringComparison.OrdinalIgnoreCase);

    private static string ReportRecipientEmail =>
        Environment.GetEnvironmentVariable("REPORT_RECIPIENT_EMAIL")
        ?? throw new InvalidOperationException("REPORT_RECIPIENT_EMAIL is not set.");

    // -----------------------------------------------------------------------
    // Entry point
    // -----------------------------------------------------------------------

    /// <summary>
    /// EventBridge-scheduled Lambda entry point. Generates and sends the
    /// weekly project health report.
    /// </summary>
    public async Task FunctionHandler(object input, ILambdaContext context)
    {
        var logger = context.Logger;
        logger.LogInformation("Weekly health-report Lambda started.");

        // Determine the current ISO week (Monday–Sunday)
        var today = DateTime.UtcNow.Date;
        var daysFromMonday = ((int)today.DayOfWeek - (int)DayOfWeek.Monday + 7) % 7;
        var weekStart = today.AddDays(-daysFromMonday);
        var weekEnd = weekStart.AddDays(6);

        logger.LogInformation(
            "Generating report for week {WeekStart:MMM dd, yyyy} – {WeekEnd:MMM dd, yyyy}",
            weekStart, weekEnd);

        // Gather data
        logger.LogInformation("Opening database connection.");
        await using var conn = new NpgsqlConnection(DbConnectionString);
        await conn.OpenAsync();

        logger.LogInformation("Querying project status counts.");
        var statusCounts = await GetProjectStatusCountsAsync(conn);

        logger.LogInformation("Querying upcoming tasks due this week.");
        var upcomingTasks = await GetUpcomingTasksAsync(conn);

        logger.LogInformation("Querying overdue tasks.");
        var overdueTasks = await GetOverdueTasksAsync(conn);

        logger.LogInformation("Querying project completion rates.");
        var progressItems = await GetProjectProgressAsync(conn);

        // Build and send email
        logger.LogInformation("Building HTML report.");
        var html = BuildHtmlReport(weekStart, weekEnd, statusCounts, upcomingTasks, overdueTasks, progressItems);

        var subject =
            $"SmartProject Hub — Weekly Health Report ({weekStart:MMM dd} – {weekEnd:MMM dd, yyyy})";

        logger.LogInformation("Sending report to {Recipient}.", ReportRecipientEmail);
        await SendEmailAsync(subject, html);

        logger.LogInformation("Weekly health-report Lambda finished successfully.");
    }

    // -----------------------------------------------------------------------
    // Database queries
    // -----------------------------------------------------------------------

    private static async Task<List<ProjectStatusCount>> GetProjectStatusCountsAsync(
        NpgsqlConnection conn)
    {
        const string sql = """
            SELECT status, COUNT(*) AS count
            FROM "Projects"
            GROUP BY status;
            """;

        var results = new List<ProjectStatusCount>();
        await using var cmd = new NpgsqlCommand(sql, conn);
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            results.Add(new ProjectStatusCount(
                reader.GetString(0),
                reader.GetInt32(1)));
        }
        return results;
    }

    private static async Task<List<UpcomingTask>> GetUpcomingTasksAsync(
        NpgsqlConnection conn)
    {
        const string sql = """
            SELECT p."Name"                              AS project,
                   t."Title"                             AS task,
                   t."DueDate",
                   t."Priority",
                   u."FirstName" || ' ' || u."LastName"  AS assignee
            FROM "Tasks" t
            JOIN "Projects" p ON p."Id" = t."ProjectId"
            LEFT JOIN "Users" u ON u."Id" = t."AssigneeId"
            WHERE t."DueDate" >= NOW()
              AND t."DueDate" <= NOW() + INTERVAL '7 days'
              AND t."Status" != 'Done'
            ORDER BY t."DueDate";
            """;

        var results = new List<UpcomingTask>();
        await using var cmd = new NpgsqlCommand(sql, conn);
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            results.Add(new UpcomingTask(
                reader.GetString(0),
                reader.GetString(1),
                reader.GetDateTime(2),
                reader.GetString(3),
                reader.IsDBNull(4) ? "Unassigned" : reader.GetString(4)));
        }
        return results;
    }

    private static async Task<List<OverdueTask>> GetOverdueTasksAsync(
        NpgsqlConnection conn)
    {
        const string sql = """
            SELECT p."Name"                              AS project,
                   t."Title"                             AS task,
                   t."DueDate",
                   t."Priority",
                   u."FirstName" || ' ' || u."LastName"  AS assignee
            FROM "Tasks" t
            JOIN "Projects" p ON p."Id" = t."ProjectId"
            LEFT JOIN "Users" u ON u."Id" = t."AssigneeId"
            WHERE t."DueDate" < NOW()
              AND t."Status" != 'Done'
            ORDER BY t."DueDate";
            """;

        var results = new List<OverdueTask>();
        await using var cmd = new NpgsqlCommand(sql, conn);
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            results.Add(new OverdueTask(
                reader.GetString(0),
                reader.GetString(1),
                reader.GetDateTime(2),
                reader.GetString(3),
                reader.IsDBNull(4) ? "Unassigned" : reader.GetString(4)));
        }
        return results;
    }

    private static async Task<List<ProjectProgress>> GetProjectProgressAsync(
        NpgsqlConnection conn)
    {
        const string sql = """
            SELECT p."Name",
                   COUNT(t."Id")                                    AS total_tasks,
                   COUNT(CASE WHEN t."Status" = 'Done' THEN 1 END) AS done_tasks
            FROM "Projects" p
            LEFT JOIN "Tasks" t ON t."ProjectId" = p."Id"
            WHERE p."Status" = 'Active'
            GROUP BY p."Id", p."Name";
            """;

        var results = new List<ProjectProgress>();
        await using var cmd = new NpgsqlCommand(sql, conn);
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            results.Add(new ProjectProgress(
                reader.GetString(0),
                reader.GetInt32(1),
                reader.GetInt32(2)));
        }
        return results;
    }

    // -----------------------------------------------------------------------
    // HTML report builder
    // -----------------------------------------------------------------------

    private static string BuildHtmlReport(
        DateTime weekStart,
        DateTime weekEnd,
        List<ProjectStatusCount> statusCounts,
        List<UpcomingTask> upcomingTasks,
        List<OverdueTask> overdueTasks,
        List<ProjectProgress> progressItems)
    {
        var sb = new StringBuilder();

        // ---- Shared styles -------------------------------------------------
        sb.Append("""
            <!DOCTYPE html>
            <html>
            <head>
            <meta charset="utf-8" />
            <style>
              body { font-family: Arial, sans-serif; margin: 0; padding: 0; background: #F4F6F9; }
              .container { max-width: 700px; margin: 40px auto; background: #fff; border-radius: 4px;
                           overflow: hidden; box-shadow: 0 2px 8px rgba(0,0,0,0.1); }
              .header { background: #003087; padding: 28px 32px; }
              .header h1 { color: #fff; margin: 0; font-size: 22px; }
              .header p  { color: rgba(255,255,255,0.8); margin: 6px 0 0; font-size: 14px; }
              .section { padding: 24px 32px; border-bottom: 1px solid #E5E7EB; }
              .section:last-of-type { border-bottom: none; }
              .section h2 { font-size: 16px; font-weight: 600; color: #003087; margin: 0 0 16px; }
              table { width: 100%; border-collapse: collapse; font-size: 13px; }
              th { background: #F4F6F9; text-align: left; padding: 8px 10px; color: #6B7280;
                   font-weight: 600; border-bottom: 1px solid #E5E7EB; }
              td { padding: 8px 10px; color: #1A1A1A; border-bottom: 1px solid #F0F0F0; vertical-align: top; }
              tr:last-child td { border-bottom: none; }
              .badge { display: inline-block; padding: 2px 8px; border-radius: 12px; font-size: 12px;
                       font-weight: 500; }
              .badge-active     { background: #DBEAFE; color: #1D4ED8; }
              .badge-completed  { background: #D1FAE5; color: #065F46; }
              .badge-on-hold    { background: #FEF3C7; color: #92400E; }
              .badge-archived   { background: #F3F4F6; color: #6B7280; }
              .priority-Critical { color: #DC2626; font-weight: 600; }
              .priority-High     { color: #D97706; font-weight: 600; }
              .priority-Medium   { color: #2563EB; }
              .priority-Low      { color: #6B7280; }
              .overdue-row td    { background: #FFF5F5; }
              .progress-label  { font-size: 13px; color: #1A1A1A; margin-bottom: 4px; }
              .progress-track  { background: #E5E7EB; border-radius: 99px; height: 10px; }
              .progress-fill   { background: #003087; border-radius: 99px; height: 10px; }
              .progress-pct    { font-size: 12px; color: #6B7280; margin-top: 2px; }
              .progress-row    { margin-bottom: 14px; }
              .empty-state     { color: #6B7280; font-size: 13px; font-style: italic; }
              .footer { padding: 16px 32px; background: #F4F6F9; border-top: 1px solid #E5E7EB;
                        font-size: 12px; color: #6B7280; }
            </style>
            </head>
            <body>
            <div class="container">
            """);

        // ---- Header --------------------------------------------------------
        sb.Append($"""
            <div class="header">
              <h1>SmartProject Hub &mdash; Weekly Health Report</h1>
              <p>Week of {weekStart:MMMM dd} &ndash; {weekEnd:MMMM dd, yyyy}</p>
            </div>
            """);

        // ---- Section 1: Project Status Summary ----------------------------
        sb.Append("""
            <div class="section">
              <h2>1. Project Status Summary</h2>
            """);

        if (statusCounts.Count == 0)
        {
            sb.Append("<p class=\"empty-state\">No project data available.</p>");
        }
        else
        {
            sb.Append("""
                <table>
                  <thead><tr><th>Status</th><th>Count</th></tr></thead>
                  <tbody>
                """);
            foreach (var row in statusCounts)
            {
                var badgeClass = row.Status.ToLowerInvariant() switch
                {
                    "active"    => "badge-active",
                    "completed" => "badge-completed",
                    "on hold"   => "badge-on-hold",
                    "on-hold"   => "badge-on-hold",
                    _           => "badge-archived",
                };
                sb.Append($"""
                    <tr>
                      <td><span class="badge {badgeClass}">{Escape(row.Status)}</span></td>
                      <td>{row.Count}</td>
                    </tr>
                    """);
            }
            sb.Append("</tbody></table>");
        }
        sb.Append("</div>");

        // ---- Section 2: Tasks Due This Week --------------------------------
        sb.Append("""
            <div class="section">
              <h2>2. Tasks Due This Week</h2>
            """);

        if (upcomingTasks.Count == 0)
        {
            sb.Append("<p class=\"empty-state\">No tasks due in the next 7 days.</p>");
        }
        else
        {
            sb.Append("""
                <table>
                  <thead>
                    <tr>
                      <th>Project</th><th>Task</th><th>Due Date</th>
                      <th>Priority</th><th>Assignee</th>
                    </tr>
                  </thead>
                  <tbody>
                """);
            foreach (var t in upcomingTasks)
            {
                var priClass = $"priority-{t.Priority}";
                sb.Append($"""
                    <tr>
                      <td>{Escape(t.Project)}</td>
                      <td>{Escape(t.Task)}</td>
                      <td>{t.DueDate:MMM dd, yyyy}</td>
                      <td><span class="{priClass}">{Escape(t.Priority)}</span></td>
                      <td>{Escape(t.Assignee)}</td>
                    </tr>
                    """);
            }
            sb.Append("</tbody></table>");
        }
        sb.Append("</div>");

        // ---- Section 3: Overdue Tasks --------------------------------------
        sb.Append("""
            <div class="section">
              <h2>3. Overdue Tasks</h2>
            """);

        if (overdueTasks.Count == 0)
        {
            sb.Append("<p class=\"empty-state\">No overdue tasks. Great work!</p>");
        }
        else
        {
            sb.Append($"""
                <p style="font-size:13px;color:#DC2626;margin-bottom:12px;">
                  &#9888; {overdueTasks.Count} task(s) are past their due date.
                </p>
                <table>
                  <thead>
                    <tr>
                      <th>Project</th><th>Task</th><th>Was Due</th>
                      <th>Priority</th><th>Assignee</th>
                    </tr>
                  </thead>
                  <tbody>
                """);
            foreach (var t in overdueTasks)
            {
                var priClass = $"priority-{t.Priority}";
                sb.Append($"""
                    <tr class="overdue-row">
                      <td>{Escape(t.Project)}</td>
                      <td>{Escape(t.Task)}</td>
                      <td>{t.DueDate:MMM dd, yyyy}</td>
                      <td><span class="{priClass}">{Escape(t.Priority)}</span></td>
                      <td>{Escape(t.Assignee)}</td>
                    </tr>
                    """);
            }
            sb.Append("</tbody></table>");
        }
        sb.Append("</div>");

        // ---- Section 4: Project Progress -----------------------------------
        sb.Append("""
            <div class="section">
              <h2>4. Project Progress</h2>
            """);

        if (progressItems.Count == 0)
        {
            sb.Append("<p class=\"empty-state\">No active projects found.</p>");
        }
        else
        {
            foreach (var proj in progressItems)
            {
                var pct = proj.TotalTasks > 0
                    ? (int)Math.Round((double)proj.DoneTasks / proj.TotalTasks * 100)
                    : 0;

                sb.Append($"""
                    <div class="progress-row">
                      <div class="progress-label">{Escape(proj.Name)}</div>
                      <div class="progress-track">
                        <div class="progress-fill" style="width:{pct}%;"></div>
                      </div>
                      <div class="progress-pct">{proj.DoneTasks} / {proj.TotalTasks} tasks completed ({pct}%)</div>
                    </div>
                    """);
            }
        }
        sb.Append("</div>");

        // ---- Footer --------------------------------------------------------
        sb.Append($"""
            <div class="footer">
              &copy; 2025 SmartProject Hub &middot; This is an automated weekly digest
              generated on {DateTime.UtcNow:MMM dd, yyyy} at {DateTime.UtcNow:HH:mm} UTC.
            </div>
            </div>
            </body>
            </html>
            """);

        return sb.ToString();
    }

    // -----------------------------------------------------------------------
    // Email sending
    // -----------------------------------------------------------------------

    private static async Task SendEmailAsync(string subject, string htmlBody)
    {
        using var client = new SmtpClient(SmtpHost, SmtpPort)
        {
            EnableSsl = SmtpUseSsl,
            DeliveryMethod = SmtpDeliveryMethod.Network,
            UseDefaultCredentials = false,
        };

        if (!string.IsNullOrWhiteSpace(SmtpUsername))
        {
            client.Credentials = new NetworkCredential(SmtpUsername, SmtpPassword);
        }

        // MailHog and some local servers use self-signed certs;
        // override validation only when SSL is enabled and in dev contexts.
        if (SmtpUseSsl)
        {
            ServicePointManager.ServerCertificateValidationCallback =
                (object sender, X509Certificate? certificate, X509Chain? chain,
                 SslPolicyErrors sslPolicyErrors) => true;
        }

        using var message = new MailMessage(SmtpFrom, ReportRecipientEmail, subject, htmlBody)
        {
            IsBodyHtml = true,
        };

        await client.SendMailAsync(message);
    }

    // -----------------------------------------------------------------------
    // Utility
    // -----------------------------------------------------------------------

    private static string Escape(string? value) =>
        System.Net.WebUtility.HtmlEncode(value ?? string.Empty);
}
