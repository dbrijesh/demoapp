namespace SmartProjectHub.Core.DTOs;

public record AttachmentDto(
    Guid Id,
    Guid ProjectId,
    string FileName,
    string ContentType,
    long FileSizeBytes,
    Guid UploadedById,
    string UploadedByName,
    DateTime UploadedAt,
    string DownloadUrl);
