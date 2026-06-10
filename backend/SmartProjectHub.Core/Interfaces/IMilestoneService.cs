using SmartProjectHub.Core.DTOs;

namespace SmartProjectHub.Core.Interfaces;

public interface IMilestoneService
{
    Task<MilestoneDto?> GetMilestoneByIdAsync(Guid id);
    Task<MilestoneDto?> UpdateMilestoneAsync(Guid id, UpdateMilestoneDto dto);
    Task<bool> DeleteMilestoneAsync(Guid id);
}
