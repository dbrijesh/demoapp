using Microsoft.AspNetCore.Mvc;
using SmartProjectHub.Core.DTOs;
using SmartProjectHub.Core.Interfaces;

namespace SmartProjectHub.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProjectsController : ControllerBase
{
    private readonly IProjectService _projectService;
    private readonly IAttachmentService _attachmentService;
    private readonly ILogger<ProjectsController> _logger;

    public ProjectsController(
        IProjectService projectService,
        IAttachmentService attachmentService,
        ILogger<ProjectsController> logger)
    {
        _projectService = projectService;
        _attachmentService = attachmentService;
        _logger = logger;
    }

    /// <summary>GET /api/projects — Returns all projects</summary>
    [HttpGet]
    [ProducesResponseType(typeof(List<ProjectDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<ProjectDto>>> GetProjects()
    {
        var projects = await _projectService.GetAllProjectsAsync();
        return Ok(projects);
    }

    /// <summary>POST /api/projects — Create a new project</summary>
    [HttpPost]
    [ProducesResponseType(typeof(ProjectDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ProjectDto>> CreateProject([FromBody] CreateProjectDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
            return BadRequest(new { error = "Project name is required." });

        var project = await _projectService.CreateProjectAsync(dto);
        return CreatedAtAction(nameof(GetProject), new { id = project.Id }, project);
    }

    /// <summary>GET /api/projects/{id} — Returns project details</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ProjectDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProjectDetailDto>> GetProject(Guid id)
    {
        var project = await _projectService.GetProjectByIdAsync(id);
        if (project == null)
            return NotFound(new { error = $"Project {id} not found." });

        return Ok(project);
    }

    /// <summary>PUT /api/projects/{id} — Update a project</summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(ProjectDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProjectDto>> UpdateProject(Guid id, [FromBody] UpdateProjectDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
            return BadRequest(new { error = "Project name is required." });

        var project = await _projectService.UpdateProjectAsync(id, dto);
        if (project == null)
            return NotFound(new { error = $"Project {id} not found." });

        return Ok(project);
    }

    /// <summary>DELETE /api/projects/{id} — Delete a project</summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteProject(Guid id)
    {
        var deleted = await _projectService.DeleteProjectAsync(id);
        if (!deleted)
            return NotFound(new { error = $"Project {id} not found." });

        return NoContent();
    }

    /// <summary>GET /api/projects/{id}/stats — Returns project statistics</summary>
    [HttpGet("{id:guid}/stats")]
    [ProducesResponseType(typeof(ProjectStatsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProjectStatsDto>> GetProjectStats(Guid id)
    {
        var stats = await _projectService.GetProjectStatsAsync(id);
        if (stats == null)
            return NotFound(new { error = $"Project {id} not found." });

        return Ok(stats);
    }

    /// <summary>GET /api/projects/{id}/milestones — Returns project milestones</summary>
    [HttpGet("{id:guid}/milestones")]
    [ProducesResponseType(typeof(List<MilestoneDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<MilestoneDto>>> GetProjectMilestones(Guid id)
    {
        var milestones = await _projectService.GetProjectMilestonesAsync(id);
        return Ok(milestones);
    }

    /// <summary>POST /api/projects/{id}/milestones — Create a milestone for a project</summary>
    [HttpPost("{id:guid}/milestones")]
    [ProducesResponseType(typeof(MilestoneDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MilestoneDto>> CreateMilestone(Guid id, [FromBody] CreateMilestoneDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
            return BadRequest(new { error = "Milestone name is required." });

        var milestone = await _projectService.CreateMilestoneAsync(id, dto);
        if (milestone == null)
            return NotFound(new { error = $"Project {id} not found." });

        return CreatedAtAction(
            nameof(MilestonesController.GetMilestone),
            "Milestones",
            new { id = milestone.Id },
            milestone);
    }

    /// <summary>GET /api/projects/{id}/tasks — Returns project tasks</summary>
    [HttpGet("{id:guid}/tasks")]
    [ProducesResponseType(typeof(List<TaskDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<TaskDto>>> GetProjectTasks(Guid id)
    {
        var tasks = await _projectService.GetProjectTasksAsync(id);
        return Ok(tasks);
    }

    /// <summary>GET /api/projects/{id}/attachments — Returns project attachments</summary>
    [HttpGet("{id:guid}/attachments")]
    [ProducesResponseType(typeof(List<AttachmentDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<AttachmentDto>>> GetProjectAttachments(Guid id)
    {
        var attachments = await _projectService.GetProjectAttachmentsAsync(id);
        return Ok(attachments);
    }

    /// <summary>POST /api/projects/{id}/attachments — Upload an attachment to a project</summary>
    [HttpPost("{id:guid}/attachments")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(AttachmentDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AttachmentDto>> UploadAttachment(
        Guid id,
        IFormFile file,
        [FromForm] Guid uploadedById)
    {
        if (file == null || file.Length == 0)
            return BadRequest(new { error = "A file is required." });

        if (uploadedById == Guid.Empty)
            return BadRequest(new { error = "uploadedById is required." });

        try
        {
            var attachment = await _attachmentService.UploadAttachmentAsync(id, file, uploadedById);
            return CreatedAtAction(
                nameof(AttachmentsController.DownloadAttachment),
                "Attachments",
                new { id = attachment.Id },
                attachment);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to upload attachment for project {ProjectId}", id);
            return StatusCode(StatusCodes.Status500InternalServerError, new { error = "Failed to upload the file." });
        }
    }
}
