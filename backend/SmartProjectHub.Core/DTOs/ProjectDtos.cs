using SmartProjectHub.Core.Enums;

namespace SmartProjectHub.Core.DTOs;

public record ProjectDto(
    Guid Id,
    string Name,
    string Description,
    string Status,
    DateTime StartDate,
    DateTime? EndDate,
    Guid OwnerId,
    string OwnerName,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    int TaskCount,
    int CompletedTaskCount,
    int MilestoneCount);

public record CreateProjectDto(
    string Name,
    string Description,
    ProjectStatus Status,
    DateTime StartDate,
    DateTime? EndDate,
    Guid OwnerId);

public record UpdateProjectDto(
    string Name,
    string Description,
    ProjectStatus Status,
    DateTime StartDate,
    DateTime? EndDate,
    Guid OwnerId);

public record ProjectDetailDto(
    Guid Id,
    string Name,
    string Description,
    string Status,
    DateTime StartDate,
    DateTime? EndDate,
    Guid OwnerId,
    string OwnerName,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    List<MilestoneDto> Milestones,
    List<TaskDto> Tasks,
    int TaskCount,
    int CompletedTaskCount);

public record ProjectStatsDto(
    int TotalTasks,
    int CompletedTasks,
    int OverdueTasks,
    int TotalMilestones,
    int CompletedMilestones,
    double CompletionPercentage,
    Dictionary<string, int> TasksByStatus,
    Dictionary<string, int> TasksByPriority);
