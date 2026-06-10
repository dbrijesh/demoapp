using Microsoft.AspNetCore.Mvc;
using SmartProjectHub.Core.Interfaces;

namespace SmartProjectHub.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AttachmentsController : ControllerBase
{
    private readonly IAttachmentService _attachmentService;
    private readonly ILogger<AttachmentsController> _logger;

    public AttachmentsController(IAttachmentService attachmentService, ILogger<AttachmentsController> logger)
    {
        _attachmentService = attachmentService;
        _logger = logger;
    }

    /// <summary>GET /api/attachments/{id}/download — Download an attachment</summary>
    [HttpGet("{id:guid}/download")]
    [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DownloadAttachment(Guid id)
    {
        var result = await _attachmentService.DownloadAttachmentAsync(id);
        if (result == null)
            return NotFound(new { error = $"Attachment {id} not found." });

        var (fileStream, contentType, fileName) = result.Value;
        return File(fileStream, contentType, fileName);
    }

    /// <summary>DELETE /api/attachments/{id} — Delete an attachment</summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteAttachment(Guid id)
    {
        var deleted = await _attachmentService.DeleteAttachmentAsync(id);
        if (!deleted)
            return NotFound(new { error = $"Attachment {id} not found." });

        return NoContent();
    }
}
