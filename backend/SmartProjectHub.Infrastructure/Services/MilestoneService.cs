using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SmartProjectHub.Core.DTOs;
using SmartProjectHub.Core.Enums;
using TaskStatus = SmartProjectHub.Core.Enums.TaskStatus;
using SmartProjectHub.Core.Interfaces;
using SmartProjectHub.Infrastructure.Data;

namespace SmartProjectHub.Infrastructure.Services;

public class MilestoneService : IMilestoneService
{
    private readonly AppDbContext _context;
    private readonly ILogger<MilestoneService> _logger;

    public MilestoneService(AppDbContext context, ILogger<MilestoneService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<MilestoneDto?> GetMilestoneByIdAsync(Guid id)
    {
        _logger.LogInformation("Fetching milestone {MilestoneId}", id);

        var milestone = await _context.Milestones
            .Include(m => m.Tasks)
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.Id == id);

        if (milestone == null)
            return null;

        return new MilestoneDto(
            milestone.Id,
            milestone.ProjectId,
            milestone.Name,
            milestone.Description,
            milestone.DueDate,
            milestone.CompletedAt,
            milestone.Status.ToString(),
            milestone.Tasks.Count,
            milestone.Tasks.Count(t => t.Status == TaskStatus.Done)
        );
    }

    public async Task<MilestoneDto?> UpdateMilestoneAsync(Guid id, UpdateMilestoneDto dto)
    {
        _logger.LogInformation("Updating milestone {MilestoneId}", id);

        var milestone = await _context.Milestones
            .Include(m => m.Tasks)
            .FirstOrDefaultAsync(m => m.Id == id);

        if (milestone == null)
            return null;

        milestone.Name = dto.Name;
        milestone.Description = dto.Description;
        milestone.DueDate = dto.DueDate;
        milestone.Status = dto.Status;

        if (dto.Status == MilestoneStatus.Completed && milestone.CompletedAt == null)
            milestone.CompletedAt = DateTime.UtcNow;
        else if (dto.Status != MilestoneStatus.Completed)
            milestone.CompletedAt = null;

        await _context.SaveChangesAsync();

        return new MilestoneDto(
            milestone.Id,
            milestone.ProjectId,
            milestone.Name,
            milestone.Description,
            milestone.DueDate,
            milestone.CompletedAt,
            milestone.Status.ToString(),
            milestone.Tasks.Count,
            milestone.Tasks.Count(t => t.Status == TaskStatus.Done)
        );
    }

    public async Task<bool> DeleteMilestoneAsync(Guid id)
    {
        _logger.LogInformation("Deleting milestone {MilestoneId}", id);

        var milestone = await _context.Milestones.FindAsync(id);
        if (milestone == null)
            return false;

        _context.Milestones.Remove(milestone);
        await _context.SaveChangesAsync();
        return true;
    }
}
