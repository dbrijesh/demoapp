namespace SmartProjectHub.Core.Enums;

public enum ProjectStatus
{
    Planning,
    Active,
    OnHold,
    Completed,
    Cancelled
}

public enum MilestoneStatus
{
    Pending,
    InProgress,
    Completed,
    Missed
}

public enum TaskStatus
{
    Todo,
    InProgress,
    InReview,
    Done,
    Blocked
}

public enum TaskPriority
{
    Low,
    Medium,
    High,
    Critical
}

public enum UserRole
{
    Developer,
    Designer,
    Manager,
    Lead,
    QA,
    DevOps
}
