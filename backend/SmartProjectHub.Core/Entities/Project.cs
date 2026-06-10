using SmartProjectHub.Core.Enums;

namespace SmartProjectHub.Core.Entities;

public class Project
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public ProjectStatus Status { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public Guid OwnerId { get; set; }
    public User Owner { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public List<Milestone> Milestones { get; set; } = new();
    public List<ProjectTask> Tasks { get; set; } = new();
    public List<Attachment> Attachments { get; set; } = new();
}
