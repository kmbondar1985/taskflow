using TaskFlow.Domain.Enums;

namespace TaskFlow.Domain.Entities;

public class WorkItem
{
    public Guid Id { get; set; }
    public long Code { get; set; }
    public Guid SpaceId { get; set; }
    public Space Space { get; set; } = null!;

    public Guid? ParentId { get; set; }
    public WorkItem? Parent { get; set; }
    public ICollection<WorkItem> Children { get; set; } = new List<WorkItem>();

    public WorkItemType ItemType { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }

    public Guid StatusId { get; set; }
    public WorkflowStatus Status { get; set; } = null!;

    public WorkItemPriority Priority { get; set; } = WorkItemPriority.Normal;
    public Guid AuthorId { get; set; }
    public User Author { get; set; } = null!;

    public DateTimeOffset? DueDate { get; set; }
    public double BoardOrder { get; set; } = 1000.0;
    public string CustomFieldsJson { get; set; } = "{}";

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    public bool IsDeleted { get; set; }

    public ICollection<WorkItemAssignee> Assignees { get; set; } = new List<WorkItemAssignee>();
    public ICollection<WorkItemComment> Comments { get; set; } = new List<WorkItemComment>();
    public ICollection<WorkItemAttachment> Attachments { get; set; } = new List<WorkItemAttachment>();
}

public class WorkItemAssignee
{
    public Guid WorkItemId { get; set; }
    public WorkItem WorkItem { get; set; } = null!;

    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
}

public class WorkItemComment
{
    public Guid Id { get; set; }
    public Guid WorkItemId { get; set; }
    public WorkItem WorkItem { get; set; } = null!;

    public Guid AuthorId { get; set; }
    public User Author { get; set; } = null!;

    public string Body { get; set; } = string.Empty;
    public bool IsSystemEvent { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? UpdatedAt { get; set; }
}

public class WorkItemAttachment
{
    public Guid Id { get; set; }
    public Guid WorkItemId { get; set; }
    public WorkItem WorkItem { get; set; } = null!;

    public Guid UploadedById { get; set; }
    public User UploadedBy { get; set; } = null!;

    public string OriginalFileName { get; set; } = string.Empty;
    public string StoragePath { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
