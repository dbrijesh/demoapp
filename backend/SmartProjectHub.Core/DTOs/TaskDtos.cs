using SmartProjectHub.Core.Enums;
using TaskStatus = SmartProjectHub.Core.Enums.TaskStatus;

namespace SmartProjectHub.Core.DTOs;

public record TaskDto(
    Guid Id,
    Guid ProjectId,
    string ProjectName,
    Guid? MilestoneId,
    string? MilestoneName,
    string Title,
    string Description,
    string Status,
    string Priority,
    Guid? AssigneeId,
    string? AssigneeName,
    DateTime? DueDate,
    DateTime CreatedAt,
    DateTime UpdatedAt);

public record CreateTaskDto(
    Guid ProjectId,
    Guid? MilestoneId,
    string Title,
    string Description,
    TaskStatus Status,
    TaskPriority Priority,
    Guid? AssigneeId,
    DateTime? DueDate);

public record UpdateTaskDto(
    Guid? MilestoneId,
    string Title,
    string Description,
    TaskStatus Status,
    TaskPriority Priority,
    Guid? AssigneeId,
    DateTime? DueDate);

public record UpdateTaskStatusDto(TaskStatus Status);
