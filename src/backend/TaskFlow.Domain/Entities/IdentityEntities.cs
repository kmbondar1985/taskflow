namespace TaskFlow.Domain.Entities;

public class User
{
    public Guid Id { get; set; }
    public string? AdSid { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public bool IsSystemAdmin { get; set; }
    public DateTimeOffset? LastLdapSyncAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public ICollection<UserAdGroup> AdGroups { get; set; } = new List<UserAdGroup>();
    public ICollection<WorkItemAssignee> AssignedItems { get; set; } = new List<WorkItemAssignee>();
}

public class AdGroup
{
    public Guid Id { get; set; }
    public string AdSid { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public DateTimeOffset LastSyncedAt { get; set; } = DateTimeOffset.UtcNow;

    public ICollection<UserAdGroup> Users { get; set; } = new List<UserAdGroup>();
}

public class UserAdGroup
{
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public Guid AdGroupId { get; set; }
    public AdGroup AdGroup { get; set; } = null!;
}
