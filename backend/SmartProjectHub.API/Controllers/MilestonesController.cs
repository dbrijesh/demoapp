using Microsoft.AspNetCore.Mvc;
using SmartProjectHub.Core.DTOs;
using SmartProjectHub.Core.Interfaces;

namespace SmartProjectHub.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class MilestonesController : ControllerBase
{
    private readonly IMilestoneService _milestoneService;
    private readonly ILogger<MilestonesController> _logger;

    public MilestonesController(IMilestoneService milestoneService, ILogger<MilestonesController> logger)
    {
        _milestoneService = milestoneService;
        _logger = logger;
    }

    /// <summary>GET /api/milestones/{id} — Returns a single milestone</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(MilestoneDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MilestoneDto>> GetMilestone(Guid id)
    {
        var milestone = await _milestoneService.GetMilestoneByIdAsync(id);
        if (milestone == null)
            return NotFound(new { error = $"Milestone {id} not found." });

        return Ok(milestone);
    }

    /// <summary>PUT /api/milestones/{id} — Update a milestone</summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(MilestoneDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MilestoneDto>> UpdateMilestone(Guid id, [FromBody] UpdateMilestoneDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
            return BadRequest(new { error = "Milestone name is required." });

        var milestone = await _milestoneService.UpdateMilestoneAsync(id, dto);
        if (milestone == null)
            return NotFound(new { error = $"Milestone {id} not found." });

        return Ok(milestone);
    }

    /// <summary>DELETE /api/milestones/{id} — Delete a milestone</summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteMilestone(Guid id)
    {
        var deleted = await _milestoneService.DeleteMilestoneAsync(id);
        if (!deleted)
            return NotFound(new { error = $"Milestone {id} not found." });

        return NoContent();
    }
}
