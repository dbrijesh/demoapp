using SmartProjectHub.Core.DTOs;

namespace SmartProjectHub.Core.Interfaces;

public interface IProjectService
{
    Task<List<ProjectDto>> GetAllProjectsAsync();
    Task<ProjectDetailDto?> GetProjectByIdAsync(Guid id);
    Task<ProjectDto> CreateProjectAsync(CreateProjectDto dto);
    Task<ProjectDto?> UpdateProjectAsync(Guid id, UpdateProjectDto dto);
    Task<bool> DeleteProjectAsync(Guid id);
    Task<ProjectStatsDto?> GetProjectStatsAsync(Guid id);
    Task<List<MilestoneDto>> GetProjectMilestonesAsync(Guid projectId);
    Task<MilestoneDto?> CreateMilestoneAsync(Guid projectId, CreateMilestoneDto dto);
    Task<List<TaskDto>> GetProjectTasksAsync(Guid projectId);
    Task<List<AttachmentDto>> GetProjectAttachmentsAsync(Guid projectId);
}
