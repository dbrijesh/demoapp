using Microsoft.AspNetCore.Mvc;
using SmartProjectHub.Core.DTOs;
using SmartProjectHub.Core.Enums;
using SmartProjectHub.Core.Interfaces;
using TaskStatus = SmartProjectHub.Core.Enums.TaskStatus;

namespace SmartProjectHub.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TasksController : ControllerBase
{
    private readonly ITaskService _taskService;
    private readonly ILogger<TasksController> _logger;

    public TasksController(ITaskService taskService, ILogger<TasksController> logger)
    {
        _taskService = taskService;
        _logger = logger;
    }

    /// <summary>GET /api/tasks — Returns tasks, with optional filters</summary>
    [HttpGet]
    [ProducesResponseType(typeof(List<TaskDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<TaskDto>>> GetTasks(
        [FromQuery] Guid? projectId,
        [FromQuery] Guid? milestoneId,
        [FromQuery] TaskStatus? status,
        [FromQuery] Guid? assigneeId)
    {
        var tasks = await _taskService.GetTasksAsync(projectId, milestoneId, status, assigneeId);
        return Ok(tasks);
    }

    /// <summary>POST /api/tasks — Create a new task</summary>
    [HttpPost]
    [ProducesResponseType(typeof(TaskDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<TaskDto>> CreateTask([FromBody] CreateTaskDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Title))
            return BadRequest(new { error = "Task title is required." });

        if (dto.ProjectId == Guid.Empty)
            return BadRequest(new { error = "ProjectId is required." });

        var task = await _taskService.CreateTaskAsync(dto);
        return CreatedAtAction(nameof(GetTask), new { id = task.Id }, task);
    }

    /// <summary>GET /api/tasks/{id} — Returns a single task</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(TaskDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TaskDto>> GetTask(Guid id)
    {
        var task = await _taskService.GetTaskByIdAsync(id);
        if (task == null)
            return NotFound(new { error = $"Task {id} not found." });

        return Ok(task);
    }

    /// <summary>PUT /api/tasks/{id} — Update a task</summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(TaskDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TaskDto>> UpdateTask(Guid id, [FromBody] UpdateTaskDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Title))
            return BadRequest(new { error = "Task title is required." });

        var task = await _taskService.UpdateTaskAsync(id, dto);
        if (task == null)
            return NotFound(new { error = $"Task {id} not found." });

        return Ok(task);
    }

    /// <summary>DELETE /api/tasks/{id} — Delete a task</summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteTask(Guid id)
    {
        var deleted = await _taskService.DeleteTaskAsync(id);
        if (!deleted)
            return NotFound(new { error = $"Task {id} not found." });

        return NoContent();
    }

    /// <summary>PUT /api/tasks/{id}/status — Update task status only</summary>
    [HttpPut("{id:guid}/status")]
    [ProducesResponseType(typeof(TaskDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TaskDto>> UpdateTaskStatus(Guid id, [FromBody] UpdateTaskStatusDto dto)
    {
        var task = await _taskService.UpdateTaskStatusAsync(id, dto.Status);
        if (task == null)
            return NotFound(new { error = $"Task {id} not found." });

        return Ok(task);
    }
}
