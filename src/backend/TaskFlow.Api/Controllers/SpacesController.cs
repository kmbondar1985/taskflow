using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Api.Services;
using TaskFlow.Domain.Entities;
using TaskFlow.Domain.Enums;
using TaskFlow.Infrastructure.Persistence;

namespace TaskFlow.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class SpacesController(AppDbContext db, ICurrentUserService currentUser) : ControllerBase
{
    public record CreateSpaceRequest(string Name, string? Description, bool IsPrivate);
    public record AddSpaceMemberRequest(Guid? UserId, Guid? AdGroupId, SpaceRole Role);

    [HttpGet]
    public async Task<IActionResult> GetMySpaces(CancellationToken ct)
    {
        var userId = currentUser.UserId;
        var isAdmin = currentUser.IsSystemAdmin;

        var query = db.Spaces
            .AsNoTracking()
            .Include(s => s.Statuses.OrderBy(st => st.SortOrder))
            .AsQueryable();

        if (!isAdmin)
        {
            var userGroupIds = await db.UserAdGroups
                .Where(ug => ug.UserId == userId)
                .Select(ug => ug.AdGroupId)
                .ToListAsync(ct);

            query = query.Where(s =>
                !s.IsPrivate ||
                s.CreatedById == userId ||
                s.Members.Any(m => m.UserId == userId || (m.AdGroupId != null && userGroupIds.Contains(m.AdGroupId.Value))));
        }

        var spaces = await query
            .OrderBy(s => s.CreatedAt)
            .Select(s => new
            {
                s.Id,
                s.Name,
                s.Description,
                s.IsPrivate,
                s.CreatedAt,
                Statuses = s.Statuses.OrderBy(st => st.SortOrder).Select(st => new
                {
                    st.Id,
                    st.Name,
                    st.Color,
                    st.Category,
                    st.SortOrder
                })
            })
            .ToListAsync(ct);

        return Ok(spaces);
    }

    [HttpPost]
    public async Task<IActionResult> CreateSpace([FromBody] CreateSpaceRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            return BadRequest(new { message = "Название пространства обязательно" });

        var userId = currentUser.UserId;
        var spaceId = Guid.NewGuid();

        var space = new Space
        {
            Id = spaceId,
            Name = request.Name.Trim(),
            Description = request.Description?.Trim(),
            IsPrivate = request.IsPrivate,
            CreatedById = userId,
            CreatedAt = DateTimeOffset.UtcNow,
            Members = new List<SpaceMember>
            {
                new()
                {
                    Id = Guid.NewGuid(),
                    SpaceId = spaceId,
                    UserId = userId,
                    Role = SpaceRole.Admin
                }
            },
            Statuses = new List<WorkflowStatus>
            {
                new() { Id = Guid.NewGuid(), SpaceId = spaceId, Name = "Бэклог", Color = "#64748B", Category = StatusCategory.Active, SortOrder = 10 },
                new() { Id = Guid.NewGuid(), SpaceId = spaceId, Name = "В работе", Color = "#3B82F6", Category = StatusCategory.Active, SortOrder = 20 },
                new() { Id = Guid.NewGuid(), SpaceId = spaceId, Name = "На ревью", Color = "#F59E0B", Category = StatusCategory.Active, SortOrder = 30 },
                new() { Id = Guid.NewGuid(), SpaceId = spaceId, Name = "Готово", Color = "#10B981", Category = StatusCategory.Completed, SortOrder = 40 }
            }
        };

        db.Spaces.Add(space);
        await db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetMySpaces), new { id = space.Id }, new
        {
            space.Id,
            space.Name,
            space.Description,
            space.IsPrivate,
            Statuses = space.Statuses.Select(st => new { st.Id, st.Name, st.Color, st.Category, st.SortOrder })
        });
    }

    [HttpPost("{spaceId:guid}/members")]
    public async Task<IActionResult> AddMember(Guid spaceId, [FromBody] AddSpaceMemberRequest request, CancellationToken ct)
    {
        if ((request.UserId == null && request.AdGroupId == null) || (request.UserId != null && request.AdGroupId != null))
            return BadRequest(new { message = "Укажите либо UserId, либо AdGroupId" });

        var canManage = currentUser.IsSystemAdmin || await db.SpaceMembers
            .AnyAsync(m => m.SpaceId == spaceId && m.UserId == currentUser.UserId && m.Role == SpaceRole.Admin, ct);

        if (!canManage)
            return Forbid();

        var member = new SpaceMember
        {
            Id = Guid.NewGuid(),
            SpaceId = spaceId,
            UserId = request.UserId,
            AdGroupId = request.AdGroupId,
            Role = request.Role
        };

        db.SpaceMembers.Add(member);
        await db.SaveChangesAsync(ct);

        return Ok(new { member.Id, member.SpaceId, member.UserId, member.AdGroupId, member.Role });
    }
}
