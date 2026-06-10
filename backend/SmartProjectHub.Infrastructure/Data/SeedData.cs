using SmartProjectHub.Core.Entities;
using SmartProjectHub.Core.Enums;
using TaskStatus = SmartProjectHub.Core.Enums.TaskStatus;

namespace SmartProjectHub.Infrastructure.Data;

public static class SeedData
{
    public static async Task SeedAsync(AppDbContext context)
    {
        if (context.Users.Any())
            return;

        // Seed Users
        var alice = new User
        {
            Id = Guid.NewGuid(),
            FirstName = "Alice",
            LastName = "Johnson",
            Email = "alice.johnson@smartprojecthub.com",
            Role = UserRole.Lead,
            Department = "Engineering",
            IsActive = true
        };

        var bob = new User
        {
            Id = Guid.NewGuid(),
            FirstName = "Bob",
            LastName = "Smith",
            Email = "bob.smith@smartprojecthub.com",
            Role = UserRole.Developer,
            Department = "Engineering",
            IsActive = true
        };

        var carol = new User
        {
            Id = Guid.NewGuid(),
            FirstName = "Carol",
            LastName = "Davis",
            Email = "carol.davis@smartprojecthub.com",
            Role = UserRole.Designer,
            Department = "Design",
            IsActive = true
        };

        var dave = new User
        {
            Id = Guid.NewGuid(),
            FirstName = "Dave",
            LastName = "Martinez",
            Email = "dave.martinez@smartprojecthub.com",
            Role = UserRole.QA,
            Department = "Quality Assurance",
            IsActive = true
        };

        context.Users.AddRange(alice, bob, carol, dave);
        await context.SaveChangesAsync();

        // Seed Projects
        var now = DateTime.UtcNow;

        var project1 = new Project
        {
            Id = Guid.NewGuid(),
            Name = "E-Commerce Platform Redesign",
            Description = "Complete overhaul of the customer-facing e-commerce experience with modern UX and improved performance.",
            Status = ProjectStatus.Active,
            StartDate = now.AddMonths(-2),
            EndDate = now.AddMonths(4),
            OwnerId = alice.Id,
            CreatedAt = now.AddMonths(-2),
            UpdatedAt = now
        };

        var project2 = new Project
        {
            Id = Guid.NewGuid(),
            Name = "Internal Analytics Dashboard",
            Description = "Build a real-time analytics dashboard for tracking key business metrics and operational KPIs.",
            Status = ProjectStatus.Planning,
            StartDate = now.AddMonths(1),
            EndDate = now.AddMonths(7),
            OwnerId = alice.Id,
            CreatedAt = now.AddDays(-10),
            UpdatedAt = now.AddDays(-3)
        };

        context.Projects.AddRange(project1, project2);
        await context.SaveChangesAsync();

        // Seed Milestones
        var milestone1 = new Milestone
        {
            Id = Guid.NewGuid(),
            ProjectId = project1.Id,
            Name = "Discovery & Design Phase",
            Description = "Finalize UX designs, user research, and technical specifications.",
            DueDate = now.AddDays(-14),
            CompletedAt = now.AddDays(-16),
            Status = MilestoneStatus.Completed
        };

        var milestone2 = new Milestone
        {
            Id = Guid.NewGuid(),
            ProjectId = project1.Id,
            Name = "Core Backend Development",
            Description = "Implement all backend APIs, database schema, and business logic.",
            DueDate = now.AddMonths(1),
            Status = MilestoneStatus.InProgress
        };

        var milestone3 = new Milestone
        {
            Id = Guid.NewGuid(),
            ProjectId = project1.Id,
            Name = "Frontend Implementation",
            Description = "Build all UI components and integrate with backend APIs.",
            DueDate = now.AddMonths(3),
            Status = MilestoneStatus.Pending
        };

        var milestone4 = new Milestone
        {
            Id = Guid.NewGuid(),
            ProjectId = project2.Id,
            Name = "Requirements Gathering",
            Description = "Collect and document all analytics requirements from stakeholders.",
            DueDate = now.AddMonths(1).AddDays(15),
            Status = MilestoneStatus.Pending
        };

        context.Milestones.AddRange(milestone1, milestone2, milestone3, milestone4);
        await context.SaveChangesAsync();

        // Seed Tasks
        var tasks = new List<ProjectTask>
        {
            new ProjectTask
            {
                Id = Guid.NewGuid(),
                ProjectId = project1.Id,
                MilestoneId = milestone1.Id,
                Title = "Conduct user interviews and surveys",
                Description = "Interview 20 customers and compile findings into a research report.",
                Status = TaskStatus.Done,
                Priority = TaskPriority.High,
                AssigneeId = carol.Id,
                DueDate = now.AddDays(-20),
                CreatedAt = now.AddMonths(-2),
                UpdatedAt = now.AddDays(-18)
            },
            new ProjectTask
            {
                Id = Guid.NewGuid(),
                ProjectId = project1.Id,
                MilestoneId = milestone1.Id,
                Title = "Create wireframes for checkout flow",
                Description = "Design low-fidelity wireframes for the new multi-step checkout experience.",
                Status = TaskStatus.Done,
                Priority = TaskPriority.High,
                AssigneeId = carol.Id,
                DueDate = now.AddDays(-18),
                CreatedAt = now.AddMonths(-2),
                UpdatedAt = now.AddDays(-16)
            },
            new ProjectTask
            {
                Id = Guid.NewGuid(),
                ProjectId = project1.Id,
                MilestoneId = milestone2.Id,
                Title = "Design PostgreSQL database schema",
                Description = "Model all entities, relationships, and indexes for the new e-commerce database.",
                Status = TaskStatus.Done,
                Priority = TaskPriority.Critical,
                AssigneeId = bob.Id,
                DueDate = now.AddDays(-7),
                CreatedAt = now.AddMonths(-1),
                UpdatedAt = now.AddDays(-5)
            },
            new ProjectTask
            {
                Id = Guid.NewGuid(),
                ProjectId = project1.Id,
                MilestoneId = milestone2.Id,
                Title = "Implement product catalog API",
                Description = "Build REST endpoints for product listing, search, filtering, and detail views.",
                Status = TaskStatus.InProgress,
                Priority = TaskPriority.High,
                AssigneeId = bob.Id,
                DueDate = now.AddDays(7),
                CreatedAt = now.AddMonths(-1),
                UpdatedAt = now.AddDays(-1)
            },
            new ProjectTask
            {
                Id = Guid.NewGuid(),
                ProjectId = project1.Id,
                MilestoneId = milestone2.Id,
                Title = "Implement cart and checkout API",
                Description = "Build REST endpoints for cart management, order creation, and payment processing integration.",
                Status = TaskStatus.InProgress,
                Priority = TaskPriority.Critical,
                AssigneeId = bob.Id,
                DueDate = now.AddDays(14),
                CreatedAt = now.AddMonths(-1),
                UpdatedAt = now
            },
            new ProjectTask
            {
                Id = Guid.NewGuid(),
                ProjectId = project1.Id,
                MilestoneId = milestone2.Id,
                Title = "Write API integration tests",
                Description = "Create comprehensive test suite covering all API endpoints and edge cases.",
                Status = TaskStatus.Todo,
                Priority = TaskPriority.Medium,
                AssigneeId = dave.Id,
                DueDate = now.AddDays(21),
                CreatedAt = now.AddDays(-5),
                UpdatedAt = now.AddDays(-5)
            },
            new ProjectTask
            {
                Id = Guid.NewGuid(),
                ProjectId = project1.Id,
                MilestoneId = milestone3.Id,
                Title = "Build product listing page components",
                Description = "Implement React components for product grid, filters sidebar, and sorting controls.",
                Status = TaskStatus.Todo,
                Priority = TaskPriority.High,
                AssigneeId = carol.Id,
                DueDate = now.AddMonths(2),
                CreatedAt = now.AddDays(-3),
                UpdatedAt = now.AddDays(-3)
            },
            new ProjectTask
            {
                Id = Guid.NewGuid(),
                ProjectId = project1.Id,
                MilestoneId = milestone3.Id,
                Title = "Implement checkout flow UI",
                Description = "Build multi-step checkout wizard with address, shipping, and payment steps.",
                Status = TaskStatus.Todo,
                Priority = TaskPriority.Critical,
                AssigneeId = null,
                DueDate = now.AddMonths(2).AddDays(14),
                CreatedAt = now.AddDays(-3),
                UpdatedAt = now.AddDays(-3)
            },
            new ProjectTask
            {
                Id = Guid.NewGuid(),
                ProjectId = project2.Id,
                MilestoneId = milestone4.Id,
                Title = "Identify key business metrics",
                Description = "Work with stakeholders to define the 20 most critical KPIs for the dashboard.",
                Status = TaskStatus.InProgress,
                Priority = TaskPriority.High,
                AssigneeId = alice.Id,
                DueDate = now.AddMonths(1),
                CreatedAt = now.AddDays(-8),
                UpdatedAt = now.AddDays(-2)
            },
            new ProjectTask
            {
                Id = Guid.NewGuid(),
                ProjectId = project2.Id,
                MilestoneId = milestone4.Id,
                Title = "Draft technical architecture document",
                Description = "Document data pipeline, storage strategy, and visualization technology choices.",
                Status = TaskStatus.Todo,
                Priority = TaskPriority.Medium,
                AssigneeId = bob.Id,
                DueDate = now.AddMonths(1).AddDays(10),
                CreatedAt = now.AddDays(-8),
                UpdatedAt = now.AddDays(-8)
            }
        };

        context.Tasks.AddRange(tasks);
        await context.SaveChangesAsync();
    }
}
