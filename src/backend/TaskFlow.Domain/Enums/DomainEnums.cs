namespace TaskFlow.Domain.Enums;

public enum SpaceRole : short
{
    Viewer = 1,
    Member = 2,
    Admin = 3
}

public enum StatusCategory : short
{
    Active = 1,
    Completed = 2,
    Cancelled = 3
}

public enum WorkItemType : short
{
    Folder = 1,
    Project = 2,
    Task = 3
}

public enum WorkItemPriority : short
{
    Low = 1,
    Normal = 2,
    High = 3,
    Urgent = 4
}
