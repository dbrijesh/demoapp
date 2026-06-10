using SmartProjectHub.Core.Enums;

namespace SmartProjectHub.Core.Entities;

public class Milestone
{
    public Guid Id { get; set; }
    public Guid ProjectId { get; set; }
    public Project Project { get; set; } = null!;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime DueDate { get; set; }
    public DateTime? CompletedAt { get; set; }
    public MilestoneStatus Status { get; set; }
    public List<ProjectTask> Tasks { get; set; } = new();
}
