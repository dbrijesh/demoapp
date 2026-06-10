using SmartProjectHub.Core.DTOs;
using SmartProjectHub.Core.Enums;
using TaskStatus = SmartProjectHub.Core.Enums.TaskStatus;

namespace SmartProjectHub.Core.Interfaces;

public interface ITaskService
{
    Task<List<TaskDto>> GetTasksAsync(Guid? projectId, Guid? milestoneId, TaskStatus? status, Guid? assigneeId);
    Task<TaskDto?> GetTaskByIdAsync(Guid id);
    Task<TaskDto> CreateTaskAsync(CreateTaskDto dto);
    Task<TaskDto?> UpdateTaskAsync(Guid id, UpdateTaskDto dto);
    Task<bool> DeleteTaskAsync(Guid id);
    Task<TaskDto?> UpdateTaskStatusAsync(Guid id, TaskStatus status);
}
