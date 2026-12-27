using TaskFlow.Domain.Enums;

namespace TaskFlow.Domain.Entities;

public class Space
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsPrivate { get; set; }
    public Guid CreatedById { get; set; }
    public User CreatedBy { get; set; } = null!;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public ICollection<SpaceMember> Members { get; set; } = new List<SpaceMember>();
    public ICollection<WorkflowStatus> Statuses { get; set; } = new List<WorkflowStatus>();
    public ICollection<WorkItem> WorkItems { get; set; } = new List<WorkItem>();
}

public class SpaceMember
{
    public Guid Id { get; set; }
    public Guid SpaceId { get; set; }
    public Space Space { get; set; } = null!;

    public Guid? UserId { get; set; }
    public User? User { get; set; }

    public Guid? AdGroupId { get; set; }
    public AdGroup? AdGroup { get; set; }

    public SpaceRole Role { get; set; }
}

public class WorkflowStatus
{
    public Guid Id { get; set; }
    public Guid SpaceId { get; set; }
    public Space Space { get; set; } = null!;

    public string Name { get; set; } = string.Empty;
    public string Color { get; set; } = "#3B82F6";
    public StatusCategory Category { get; set; }
    public int SortOrder { get; set; }
}
