using SmartProjectHub.Core.Entities;

namespace SmartProjectHub.Core.Interfaces;

public interface INotificationService
{
    Task SendTaskAssignedNotificationAsync(ProjectTask task, User assignee, User? previousAssignee);
}
