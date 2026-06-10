using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SmartProjectHub.Core.DTOs;
using SmartProjectHub.Core.Entities;
using SmartProjectHub.Core.Enums;
using TaskStatus = SmartProjectHub.Core.Enums.TaskStatus;
using SmartProjectHub.Core.Interfaces;
using SmartProjectHub.Infrastructure.Data;

namespace SmartProjectHub.Infrastructure.Services;

public class ProjectService : IProjectService
{
    private readonly AppDbContext _context;
    private readonly ILogger<ProjectService> _logger;

    public ProjectService(AppDbContext context, ILogger<ProjectService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<List<ProjectDto>> GetAllProjectsAsync()
    {
        _logger.LogInformation("Fetching all projects");

        var projects = await _context.Projects
            .Include(p => p.Owner)
            .Include(p => p.Tasks)
            .Include(p => p.Milestones)
            .AsNoTracking()
            .ToListAsync();

        return projects.Select(MapToDto).ToList();
    }

    public async Task<ProjectDetailDto?> GetProjectByIdAsync(Guid id)
    {
        _logger.LogInformation("Fetching project {ProjectId}", id);

        var project = await _context.Projects
            .Include(p => p.Owner)
            .Include(p => p.Milestones)
            .Include(p => p.Tasks)
                .ThenInclude(t => t.Assignee)
            .Include(p => p.Tasks)
                .ThenInclude(t => t.Milestone)
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id);

        if (project == null)
            return null;

        var milestones = project.Milestones.Select(m => new MilestoneDto(
            m.Id,
            m.ProjectId,
            m.Name,
            m.Description,
            m.DueDate,
            m.CompletedAt,
            m.Status.ToString(),
            project.Tasks.Count(t => t.MilestoneId == m.Id),
            project.Tasks.Count(t => t.MilestoneId == m.Id && t.Status == TaskStatus.Done)
        )).ToList();

        var tasks = project.Tasks.Select(t => new TaskDto(
            t.Id,
            t.ProjectId,
            project.Name,
            t.MilestoneId,
            t.Milestone?.Name,
            t.Title,
            t.Description,
            t.Status.ToString(),
            t.Priority.ToString(),
            t.AssigneeId,
            t.Assignee?.FullName,
            t.DueDate,
            t.CreatedAt,
            t.UpdatedAt
        )).ToList();

        return new ProjectDetailDto(
            project.Id,
            project.Name,
            project.Description,
            project.Status.ToString(),
            project.StartDate,
            project.EndDate,
            project.OwnerId,
            project.Owner.FullName,
            project.CreatedAt,
            project.UpdatedAt,
            milestones,
            tasks,
            project.Tasks.Count,
            project.Tasks.Count(t => t.Status == TaskStatus.Done)
        );
    }

    public async Task<ProjectDto> CreateProjectAsync(CreateProjectDto dto)
    {
        _logger.LogInformation("Creating project {ProjectName}", dto.Name);

        var now = DateTime.UtcNow;
        var project = new Project
        {
            Id = Guid.NewGuid(),
            Name = dto.Name,
            Description = dto.Description,
            Status = dto.Status,
            StartDate = dto.StartDate,
            EndDate = dto.EndDate,
            OwnerId = dto.OwnerId,
            CreatedAt = now,
            UpdatedAt = now
        };

        _context.Projects.Add(project);
        await _context.SaveChangesAsync();

        await _context.Entry(project).Reference(p => p.Owner).LoadAsync();

        return MapToDto(project);
    }

    public async Task<ProjectDto?> UpdateProjectAsync(Guid id, UpdateProjectDto dto)
    {
        _logger.LogInformation("Updating project {ProjectId}", id);

        var project = await _context.Projects
            .Include(p => p.Owner)
            .Include(p => p.Tasks)
            .Include(p => p.Milestones)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (project == null)
            return null;

        project.Name = dto.Name;
        project.Description = dto.Description;
        project.Status = dto.Status;
        project.StartDate = dto.StartDate;
        project.EndDate = dto.EndDate;
        project.OwnerId = dto.OwnerId;
        project.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        await _context.Entry(project).Reference(p => p.Owner).LoadAsync();

        return MapToDto(project);
    }

    public async Task<bool> DeleteProjectAsync(Guid id)
    {
        _logger.LogInformation("Deleting project {ProjectId}", id);

        var project = await _context.Projects.FindAsync(id);
        if (project == null)
            return false;

        _context.Projects.Remove(project);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<ProjectStatsDto?> GetProjectStatsAsync(Guid id)
    {
        _logger.LogInformation("Fetching stats for project {ProjectId}", id);

        var project = await _context.Projects
            .Include(p => p.Tasks)
            .Include(p => p.Milestones)
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id);

        if (project == null)
            return null;

        var now = DateTime.UtcNow;
        var totalTasks = project.Tasks.Count;
        var completedTasks = project.Tasks.Count(t => t.Status == TaskStatus.Done);
        var overdueTasks = project.Tasks.Count(t =>
            t.DueDate.HasValue &&
            t.DueDate.Value < now &&
            t.Status != TaskStatus.Done);

        var totalMilestones = project.Milestones.Count;
        var completedMilestones = project.Milestones.Count(m => m.Status == MilestoneStatus.Completed);

        var completionPercentage = totalTasks > 0
            ? Math.Round((double)completedTasks / totalTasks * 100, 2)
            : 0;

        var tasksByStatus = project.Tasks
            .GroupBy(t => t.Status.ToString())
            .ToDictionary(g => g.Key, g => g.Count());

        var tasksByPriority = project.Tasks
            .GroupBy(t => t.Priority.ToString())
            .ToDictionary(g => g.Key, g => g.Count());

        return new ProjectStatsDto(
            totalTasks,
            completedTasks,
            overdueTasks,
            totalMilestones,
            completedMilestones,
            completionPercentage,
            tasksByStatus,
            tasksByPriority
        );
    }

    public async Task<List<MilestoneDto>> GetProjectMilestonesAsync(Guid projectId)
    {
        _logger.LogInformation("Fetching milestones for project {ProjectId}", projectId);

        var milestones = await _context.Milestones
            .Where(m => m.ProjectId == projectId)
            .Include(m => m.Tasks)
            .AsNoTracking()
            .ToListAsync();

        return milestones.Select(m => new MilestoneDto(
            m.Id,
            m.ProjectId,
            m.Name,
            m.Description,
            m.DueDate,
            m.CompletedAt,
            m.Status.ToString(),
            m.Tasks.Count,
            m.Tasks.Count(t => t.Status == TaskStatus.Done)
        )).ToList();
    }

    public async Task<MilestoneDto?> CreateMilestoneAsync(Guid projectId, CreateMilestoneDto dto)
    {
        _logger.LogInformation("Creating milestone for project {ProjectId}", projectId);

        var projectExists = await _context.Projects.AnyAsync(p => p.Id == projectId);
        if (!projectExists)
            return null;

        var milestone = new Milestone
        {
            Id = Guid.NewGuid(),
            ProjectId = projectId,
            Name = dto.Name,
            Description = dto.Description,
            DueDate = dto.DueDate,
            Status = MilestoneStatus.Pending
        };

        _context.Milestones.Add(milestone);
        await _context.SaveChangesAsync();

        return new MilestoneDto(
            milestone.Id,
            milestone.ProjectId,
            milestone.Name,
            milestone.Description,
            milestone.DueDate,
            milestone.CompletedAt,
            milestone.Status.ToString(),
            0,
            0
        );
    }

    public async Task<List<TaskDto>> GetProjectTasksAsync(Guid projectId)
    {
        _logger.LogInformation("Fetching tasks for project {ProjectId}", projectId);

        var project = await _context.Projects
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == projectId);

        var tasks = await _context.Tasks
            .Where(t => t.ProjectId == projectId)
            .Include(t => t.Project)
            .Include(t => t.Milestone)
            .Include(t => t.Assignee)
            .AsNoTracking()
            .ToListAsync();

        return tasks.Select(t => MapTaskToDto(t)).ToList();
    }

    public async Task<List<AttachmentDto>> GetProjectAttachmentsAsync(Guid projectId)
    {
        _logger.LogInformation("Fetching attachments for project {ProjectId}", projectId);

        var attachments = await _context.Attachments
            .Where(a => a.ProjectId == projectId)
            .Include(a => a.UploadedBy)
            .AsNoTracking()
            .ToListAsync();

        return attachments.Select(a => new AttachmentDto(
            a.Id,
            a.ProjectId,
            a.FileName,
            a.ContentType,
            a.FileSizeBytes,
            a.UploadedById,
            a.UploadedBy.FullName,
            a.UploadedAt,
            $"/api/attachments/{a.Id}/download"
        )).ToList();
    }

    private static ProjectDto MapToDto(Project project)
    {
        return new ProjectDto(
            project.Id,
            project.Name,
            project.Description,
            project.Status.ToString(),
            project.StartDate,
            project.EndDate,
            project.OwnerId,
            project.Owner?.FullName ?? string.Empty,
            project.CreatedAt,
            project.UpdatedAt,
            project.Tasks?.Count ?? 0,
            project.Tasks?.Count(t => t.Status == TaskStatus.Done) ?? 0,
            project.Milestones?.Count ?? 0
        );
    }

    private static TaskDto MapTaskToDto(ProjectTask t)
    {
        return new TaskDto(
            t.Id,
            t.ProjectId,
            t.Project?.Name ?? string.Empty,
            t.MilestoneId,
            t.Milestone?.Name,
            t.Title,
            t.Description,
            t.Status.ToString(),
            t.Priority.ToString(),
            t.AssigneeId,
            t.Assignee?.FullName,
            t.DueDate,
            t.CreatedAt,
            t.UpdatedAt
        );
    }
}
