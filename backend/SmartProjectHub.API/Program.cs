using Amazon;
using Amazon.Extensions.NETCore.Setup;
using Amazon.S3;
using Amazon.SQS;
using Microsoft.EntityFrameworkCore;
using SmartProjectHub.Core.Interfaces;
using SmartProjectHub.Infrastructure.Data;
using SmartProjectHub.Infrastructure.Services;

var builder = WebApplication.CreateBuilder(args);
var configuration = builder.Configuration;

// ─── Feature Flags ───────────────────────────────────────────────────────────
var useInMemory = configuration.GetValue<bool>("Features:UseInMemoryDatabase");
var useLocalStorage = configuration.GetValue<bool>("Features:UseLocalStorage");
var useDirectSmtp = configuration.GetValue<bool>("Features:UseDirectSmtp");

// ─── Database ────────────────────────────────────────────────────────────────
if (useInMemory)
{
    builder.Services.AddDbContext<AppDbContext>(options =>
        options.UseInMemoryDatabase("SmartProjectHubDb"));
}
else
{
    builder.Services.AddDbContext<AppDbContext>(options =>
        options.UseNpgsql(configuration.GetConnectionString("DefaultConnection")));
}

// ─── AWS Services (only when not using local alternatives) ───────────────────
if (!useLocalStorage || !useDirectSmtp)
{
    var awsOptions = new AWSOptions
    {
        Region = RegionEndpoint.GetBySystemName(configuration["S3:Region"] ?? "us-east-1")
    };
    builder.Services.AddDefaultAWSOptions(awsOptions);

    if (!useLocalStorage)
    {
        builder.Services.AddAWSService<IAmazonS3>();
    }

    if (!useDirectSmtp)
    {
        builder.Services.AddAWSService<IAmazonSQS>();
    }
}

// Register null/no-op stubs when local mode is active so DI graph resolves
if (useLocalStorage)
{
    builder.Services.AddSingleton<IAmazonS3>(_ => null!);
}

if (useDirectSmtp)
{
    builder.Services.AddSingleton<IAmazonSQS>(_ => null!);
}

// ─── Application Services ─────────────────────────────────────────────────────
builder.Services.AddScoped<IProjectService, ProjectService>();
builder.Services.AddScoped<IMilestoneService, MilestoneService>();
builder.Services.AddScoped<ITaskService, TaskService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IAttachmentService, AttachmentService>();
builder.Services.AddScoped<INotificationService, NotificationService>();

// ─── Controllers ─────────────────────────────────────────────────────────────
builder.Services.AddControllers();

// ─── Swagger / OpenAPI ───────────────────────────────────────────────────────
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "SmartProject Hub API",
        Version = "v1",
        Description = "A project & resource tracker API built with ASP.NET Core 8"
    });
});

// ─── CORS ────────────────────────────────────────────────────────────────────
var allowedOrigins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? new[] { "http://localhost:4200" };

builder.Services.AddCors(options =>
{
    options.AddPolicy("DefaultCorsPolicy", policy =>
    {
        policy.WithOrigins(allowedOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

// ─── Health Checks ────────────────────────────────────────────────────────────
builder.Services.AddHealthChecks();

var app = builder.Build();

// ─── Seed Data (InMemory only) ────────────────────────────────────────────────
if (useInMemory)
{
    using var scope = app.Services.CreateScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await SeedData.SeedAsync(dbContext);
}

// ─── Middleware Pipeline ──────────────────────────────────────────────────────
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "SmartProject Hub API v1");
        options.RoutePrefix = "swagger";
    });
}

app.UseCors("DefaultCorsPolicy");

app.UseAuthorization();

app.MapControllers();

app.MapHealthChecks("/health");

app.Run();
