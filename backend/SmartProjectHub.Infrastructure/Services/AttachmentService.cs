using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SmartProjectHub.Core.DTOs;
using SmartProjectHub.Core.Entities;
using SmartProjectHub.Core.Interfaces;
using SmartProjectHub.Infrastructure.Data;

namespace SmartProjectHub.Infrastructure.Services;

public class AttachmentService : IAttachmentService
{
    private readonly AppDbContext _context;
    private readonly IConfiguration _configuration;
    private readonly ILogger<AttachmentService> _logger;
    private readonly IAmazonS3? _s3Client;
    private readonly bool _useLocalStorage;
    private readonly string _localStoragePath;
    private readonly string _bucketName;

    public AttachmentService(
        AppDbContext context,
        IConfiguration configuration,
        ILogger<AttachmentService> logger,
        IAmazonS3? s3Client = null)
    {
        _context = context;
        _configuration = configuration;
        _logger = logger;
        _s3Client = s3Client;
        _useLocalStorage = configuration.GetValue<bool>("Features:UseLocalStorage");
        _localStoragePath = configuration["S3:LocalStoragePath"] ?? "uploads";
        _bucketName = configuration["S3:BucketName"] ?? "smartprojecthub-attachments";

        if (_useLocalStorage && !Directory.Exists(_localStoragePath))
        {
            Directory.CreateDirectory(_localStoragePath);
        }
    }

    public async Task<AttachmentDto> UploadAttachmentAsync(Guid projectId, IFormFile file, Guid uploadedById)
    {
        _logger.LogInformation("Uploading attachment for project {ProjectId}", projectId);

        string s3Key;
        if (_useLocalStorage)
        {
            s3Key = await SaveToLocalStorageAsync(file, projectId);
        }
        else
        {
            s3Key = await UploadToS3Async(file, projectId);
        }

        var attachment = new Attachment
        {
            Id = Guid.NewGuid(),
            ProjectId = projectId,
            FileName = file.FileName,
            S3Key = s3Key,
            ContentType = file.ContentType,
            FileSizeBytes = file.Length,
            UploadedById = uploadedById,
            UploadedAt = DateTime.UtcNow
        };

        _context.Attachments.Add(attachment);
        await _context.SaveChangesAsync();

        await _context.Entry(attachment).Reference(a => a.UploadedBy).LoadAsync();

        var downloadUrl = _useLocalStorage
            ? $"/api/attachments/{attachment.Id}/download"
            : await GeneratePresignedUrlAsync(s3Key);

        return new AttachmentDto(
            attachment.Id,
            attachment.ProjectId,
            attachment.FileName,
            attachment.ContentType,
            attachment.FileSizeBytes,
            attachment.UploadedById,
            attachment.UploadedBy?.FullName ?? string.Empty,
            attachment.UploadedAt,
            downloadUrl
        );
    }

    public async Task<(Stream FileStream, string ContentType, string FileName)?> DownloadAttachmentAsync(Guid attachmentId)
    {
        _logger.LogInformation("Downloading attachment {AttachmentId}", attachmentId);

        var attachment = await _context.Attachments
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == attachmentId);

        if (attachment == null)
            return null;

        if (_useLocalStorage)
        {
            var filePath = Path.Combine(_localStoragePath, attachment.S3Key);
            if (!File.Exists(filePath))
                return null;

            var fileStream = new FileStream(filePath, FileMode.Open, FileAccess.Read);
            return (fileStream, attachment.ContentType, attachment.FileName);
        }
        else
        {
            if (_s3Client == null)
                throw new InvalidOperationException("S3 client is not configured.");

            var request = new GetObjectRequest
            {
                BucketName = _bucketName,
                Key = attachment.S3Key
            };

            var response = await _s3Client.GetObjectAsync(request);
            return (response.ResponseStream, attachment.ContentType, attachment.FileName);
        }
    }

    public async Task<bool> DeleteAttachmentAsync(Guid attachmentId)
    {
        _logger.LogInformation("Deleting attachment {AttachmentId}", attachmentId);

        var attachment = await _context.Attachments.FindAsync(attachmentId);
        if (attachment == null)
            return false;

        if (_useLocalStorage)
        {
            var filePath = Path.Combine(_localStoragePath, attachment.S3Key);
            if (File.Exists(filePath))
                File.Delete(filePath);
        }
        else
        {
            if (_s3Client != null)
            {
                var deleteRequest = new DeleteObjectRequest
                {
                    BucketName = _bucketName,
                    Key = attachment.S3Key
                };
                await _s3Client.DeleteObjectAsync(deleteRequest);
            }
        }

        _context.Attachments.Remove(attachment);
        await _context.SaveChangesAsync();
        return true;
    }

    private async Task<string> SaveToLocalStorageAsync(IFormFile file, Guid projectId)
    {
        var uniqueFileName = $"{projectId}/{Guid.NewGuid()}_{Path.GetFileName(file.FileName)}";
        var projectDir = Path.Combine(_localStoragePath, projectId.ToString());

        if (!Directory.Exists(projectDir))
            Directory.CreateDirectory(projectDir);

        var fullPath = Path.Combine(_localStoragePath, uniqueFileName);

        await using var stream = new FileStream(fullPath, FileMode.Create);
        await file.CopyToAsync(stream);

        return uniqueFileName;
    }

    private async Task<string> UploadToS3Async(IFormFile file, Guid projectId)
    {
        if (_s3Client == null)
            throw new InvalidOperationException("S3 client is not configured.");

        var s3Key = $"attachments/{projectId}/{Guid.NewGuid()}_{Path.GetFileName(file.FileName)}";

        using var memoryStream = new MemoryStream();
        await file.CopyToAsync(memoryStream);
        memoryStream.Position = 0;

        var putRequest = new PutObjectRequest
        {
            BucketName = _bucketName,
            Key = s3Key,
            InputStream = memoryStream,
            ContentType = file.ContentType
        };

        await _s3Client.PutObjectAsync(putRequest);
        return s3Key;
    }

    private async Task<string> GeneratePresignedUrlAsync(string s3Key)
    {
        if (_s3Client == null)
            return string.Empty;

        var request = new GetPreSignedUrlRequest
        {
            BucketName = _bucketName,
            Key = s3Key,
            Expires = DateTime.UtcNow.AddHours(1)
        };

        return await Task.FromResult(_s3Client.GetPreSignedURL(request));
    }
}
