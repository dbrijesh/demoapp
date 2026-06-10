using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SmartProjectHub.Core.DTOs;
using SmartProjectHub.Core.Entities;
using SmartProjectHub.Core.Enums;
using TaskStatus = SmartProjectHub.Core.Enums.TaskStatus;
using SmartProjectHub.Core.Interfaces;
using SmartProjectHub.Infrastructure.Data;

namespace SmartProjectHub.Infrastructure.Services;

public class TaskService : ITaskService
{
    private readonly AppDbContext _context;
    private readonly INotificationService _notificationService;
    private readonly ILogger<TaskService> _logger;

    public TaskService(AppDbContext context, INotificationService notificationService, ILogger<TaskService> logger)
    {
        _context = context;
        _notificationService = notificationService;
        _logger = logger;
    }

    public async Task<List<TaskDto>> GetTasksAsync(Guid? projectId, Guid? milestoneId, TaskStatus? status, Guid? assigneeId)
    {
        _logger.LogInformation("Fetching tasks with filters");

        var query = _context.Tasks
            .Include(t => t.Project)
            .Include(t => t.Milestone)
            .Include(t => t.Assignee)
            .AsNoTracking()
            .AsQueryable();

        if (projectId.HasValue)
            query = query.Where(t => t.ProjectId == projectId.Value);

        if (milestoneId.HasValue)
            query = query.Where(t => t.MilestoneId == milestoneId.Value);

        if (status.HasValue)
            query = query.Where(t => t.Status == status.Value);

        if (assigneeId.HasValue)
            query = query.Where(t => t.AssigneeId == assigneeId.Value);

        var tasks = await query.ToListAsync();
        return tasks.Select(MapToDto).ToList();
    }

    public async Task<TaskDto?> GetTaskByIdAsync(Guid id)
    {
        _logger.LogInformation("Fetching task {TaskId}", id);

        var task = await _context.Tasks
            .Include(t => t.Project)
            .Include(t => t.Milestone)
            .Include(t => t.Assignee)
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == id);

        return task == null ? null : MapToDto(task);
    }

    public async Task<TaskDto> CreateTaskAsync(CreateTaskDto dto)
    {
        _logger.LogInformation("Creating task {TaskTitle}", dto.Title);

        var now = DateTime.UtcNow;
        var task = new ProjectTask
        {
            Id = Guid.NewGuid(),
            ProjectId = dto.ProjectId,
            MilestoneId = dto.MilestoneId,
            Title = dto.Title,
            Description = dto.Description,
            Status = dto.Status,
            Priority = dto.Priority,
            AssigneeId = dto.AssigneeId,
            DueDate = dto.DueDate,
            CreatedAt = now,
            UpdatedAt = now
        };

        _context.Tasks.Add(task);
        await _context.SaveChangesAsync();

        await _context.Entry(task).Reference(t => t.Project).LoadAsync();
        await _context.Entry(task).Reference(t => t.Milestone).LoadAsync();
        await _context.Entry(task).Reference(t => t.Assignee).LoadAsync();

        if (task.AssigneeId.HasValue && task.Assignee != null)
        {
            await _notificationService.SendTaskAssignedNotificationAsync(task, task.Assignee, null);
        }

        return MapToDto(task);
    }

    public async Task<TaskDto?> UpdateTaskAsync(Guid id, UpdateTaskDto dto)
    {
        _logger.LogInformation("Updating task {TaskId}", id);

        var task = await _context.Tasks
            .Include(t => t.Project)
            .Include(t => t.Milestone)
            .Include(t => t.Assignee)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (task == null)
            return null;

        var previousAssigneeId = task.AssigneeId;
        User? previousAssignee = task.Assignee;

        task.MilestoneId = dto.MilestoneId;
        task.Title = dto.Title;
        task.Description = dto.Description;
        task.Status = dto.Status;
        task.Priority = dto.Priority;
        task.AssigneeId = dto.AssigneeId;
        task.DueDate = dto.DueDate;
        task.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        await _context.Entry(task).Reference(t => t.Milestone).LoadAsync();
        await _context.Entry(task).Reference(t => t.Assignee).LoadAsync();

        if (dto.AssigneeId.HasValue && dto.AssigneeId != previousAssigneeId && task.Assignee != null)
        {
            await _notificationService.SendTaskAssignedNotificationAsync(task, task.Assignee, previousAssignee);
        }

        return MapToDto(task);
    }

    public async Task<bool> DeleteTaskAsync(Guid id)
    {
        _logger.LogInformation("Deleting task {TaskId}", id);

        var task = await _context.Tasks.FindAsync(id);
        if (task == null)
            return false;

        _context.Tasks.Remove(task);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<TaskDto?> UpdateTaskStatusAsync(Guid id, TaskStatus status)
    {
        _logger.LogInformation("Updating status for task {TaskId} to {Status}", id, status);

        var task = await _context.Tasks
            .Include(t => t.Project)
            .Include(t => t.Milestone)
            .Include(t => t.Assignee)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (task == null)
            return null;

        task.Status = status;
        task.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return MapToDto(task);
    }

    private static TaskDto MapToDto(ProjectTask t)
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
