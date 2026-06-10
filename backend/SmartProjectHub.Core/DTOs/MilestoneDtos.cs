using SmartProjectHub.Core.Enums;

namespace SmartProjectHub.Core.DTOs;

public record MilestoneDto(
    Guid Id,
    Guid ProjectId,
    string Name,
    string Description,
    DateTime DueDate,
    DateTime? CompletedAt,
    string Status,
    int TaskCount,
    int CompletedTaskCount);

public record CreateMilestoneDto(
    string Name,
    string Description,
    DateTime DueDate);

public record UpdateMilestoneDto(
    string Name,
    string Description,
    DateTime DueDate,
    MilestoneStatus Status);
