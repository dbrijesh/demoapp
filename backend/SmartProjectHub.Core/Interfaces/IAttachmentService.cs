using Microsoft.AspNetCore.Http;
using SmartProjectHub.Core.DTOs;

namespace SmartProjectHub.Core.Interfaces;

public interface IAttachmentService
{
    Task<AttachmentDto> UploadAttachmentAsync(Guid projectId, IFormFile file, Guid uploadedById);
    Task<(Stream FileStream, string ContentType, string FileName)?> DownloadAttachmentAsync(Guid attachmentId);
    Task<bool> DeleteAttachmentAsync(Guid attachmentId);
}
