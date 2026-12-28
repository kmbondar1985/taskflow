using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Novell.Directory.Ldap;
using TaskFlow.Domain.Entities;
using TaskFlow.Infrastructure.Persistence;

namespace TaskFlow.Infrastructure.Auth;

public record AuthResult(string AccessToken, UserProfileDto User);
public record UserProfileDto(Guid Id, string Username, string Email, string DisplayName, bool IsSystemAdmin, List<string> Groups);

public class LdapAuthService(AppDbContext db, IOptions<LdapOptions> ldapOptions, IOptions<JwtOptions> jwtOptions)
{
    private readonly LdapOptions _ldapOptions = ldapOptions.Value;
    private readonly JwtOptions _jwtOptions = jwtOptions.Value;

    public async Task<AuthResult?> AuthenticateAsync(string username, string password, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            return null;

        var cleanUsername = username.Trim();
        var escapedUsername = EscapeLdapFilterValue(cleanUsername);
        var searchFilter = string.Format(_ldapOptions.UserSearchFilter, escapedUsername);

        using var connection = new LdapConnection { SecureSocketLayer = _ldapOptions.UseSsl };
        await connection.ConnectAsync(_ldapOptions.Host, _ldapOptions.Port, ct);

        // 1. Поиск пользователя под сервисной учётной записью
        await connection.BindAsync(_ldapOptions.BindDn, _ldapOptions.BindPassword, ct);

        var attrsToFetch = new[]
        {
            _ldapOptions.IdAttribute,
            _ldapOptions.UsernameAttribute,
            _ldapOptions.EmailAttribute,
            _ldapOptions.DisplayNameAttribute,
            _ldapOptions.MemberOfAttribute
        };

        var searchResults = await connection.SearchAsync(
            _ldapOptions.BaseDn,
            LdapConnection.ScopeSub,
            searchFilter,
            attrsToFetch,
            false,
            ct);

        if (!await searchResults.HasMoreAsync(ct))
            return null;

        var entry = await searchResults.NextAsync(ct);
        var userDn = entry.Dn;

        // 2. Проверка пароля самого пользователя через повторный Bind
        try
        {
            await connection.BindAsync(userDn, password, ct);
        }
        catch (LdapException)
        {
            return null;
        }

        // 3. Чтение атрибутов и извлечение имён групп
        var externalId = GetAttributeValue(entry, _ldapOptions.IdAttribute) ?? userDn;
        var actualUsername = GetAttributeValue(entry, _ldapOptions.UsernameAttribute) ?? cleanUsername;
        var email = GetAttributeValue(entry, _ldapOptions.EmailAttribute) ?? $"{actualUsername}@local";
        var displayName = GetAttributeValue(entry, _ldapOptions.DisplayNameAttribute) ?? actualUsername;
        var groupDns = GetAttributeValues(entry, _ldapOptions.MemberOfAttribute);

        var groupNames = groupDns
            .Select(ExtractCnFromDn)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        // 4. Синхронизация профиля и групп в PostgreSQL
        var user = await SyncUserAndGroupsAsync(externalId, actualUsername, email, displayName, groupDns, ct);

        // 5. Генерация JWT
        var token = GenerateJwtToken(user, groupNames);
        var profile = new UserProfileDto(user.Id, user.Username, user.Email, user.DisplayName, user.IsSystemAdmin, groupNames);

        return new AuthResult(token, profile);
    }

    private async Task<User> SyncUserAndGroupsAsync(
        string externalId,
        string username,
        string email,
        string displayName,
        List<string> groupDns,
        CancellationToken ct)
    {
        var user = await db.Users
            .Include(u => u.AdGroups)
            .FirstOrDefaultAsync(u => u.AdSid == externalId || u.Username == username, ct);

        var isAdmin = groupDns
            .Select(ExtractCnFromDn)
            .Any(g => _ldapOptions.AdminGroups.Contains(g, StringComparer.OrdinalIgnoreCase));

        if (user == null)
        {
            user = new User
            {
                Id = Guid.NewGuid(),
                AdSid = externalId,
                Username = username,
                Email = email,
                DisplayName = displayName,
                IsActive = true,
                IsSystemAdmin = isAdmin,
                LastLdapSyncAt = DateTimeOffset.UtcNow
            };
            db.Users.Add(user);
        }
        else
        {
            user.AdSid = externalId;
            user.Username = username;
            user.Email = email;
            user.DisplayName = displayName;
            user.IsSystemAdmin = isAdmin;
            user.LastLdapSyncAt = DateTimeOffset.UtcNow;
        }

        var existingGroups = await db.AdGroups
            .Where(g => groupDns.Contains(g.AdSid))
            .ToListAsync(ct);

        var targetGroupIds = new HashSet<Guid>();

        foreach (var dn in groupDns)
        {
            var cn = ExtractCnFromDn(dn);
            var group = existingGroups.FirstOrDefault(g => g.AdSid == dn);
            if (group == null)
            {
                group = new AdGroup
                {
                    Id = Guid.NewGuid(),
                    AdSid = dn,
                    Name = cn,
                    LastSyncedAt = DateTimeOffset.UtcNow
                };
                db.AdGroups.Add(group);
            }
            else
            {
                group.Name = cn;
                group.LastSyncedAt = DateTimeOffset.UtcNow;
            }
            targetGroupIds.Add(group.Id);
        }

        user.AdGroups.RemoveWhere(ug => !targetGroupIds.Contains(ug.AdGroupId));
        var currentIds = user.AdGroups.Select(ug => ug.AdGroupId).ToHashSet();

        foreach (var gid in targetGroupIds.Where(id => !currentIds.Contains(id)))
        {
            user.AdGroups.Add(new UserAdGroup { UserId = user.Id, AdGroupId = gid });
        }

        await db.SaveChangesAsync(ct);
        return user;
    }

    private string GenerateJwtToken(User user, List<string> groups)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtOptions.SecretKey));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.UniqueName, user.Username),
            new(JwtRegisteredClaimNames.Email, user.Email),
            new("display_name", user.DisplayName),
            new("is_system_admin", user.IsSystemAdmin.ToString().ToLowerInvariant())
        };

        foreach (var group in groups)
        {
            claims.Add(new Claim(ClaimTypes.Role, group));
        }

        var token = new JwtSecurityToken(
            issuer: _jwtOptions.Issuer,
            audience: _jwtOptions.Audience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(_jwtOptions.ExpirationMinutes),
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private static string? GetAttributeValue(LdapEntry entry, string attrName)
    {
        try
        {
            var attrSet = entry.GetAttributeSet();
            return attrSet.ContainsKey(attrName)
                ? attrSet.GetAttribute(attrName).StringValue
                : null;
        }
        catch
        {
            return null;
        }
    }

    private static List<string> GetAttributeValues(LdapEntry entry, string attrName)
    {
        try
        {
            var attrSet = entry.GetAttributeSet();
            if (!attrSet.ContainsKey(attrName))
                return [];

            return [.. attrSet.GetAttribute(attrName).StringValueArray];
        }
        catch
        {
            return [];
        }
    }

    private static string ExtractCnFromDn(string dn)
    {
        var firstPart = dn.Split(',', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? dn;
        var eqIndex = firstPart.IndexOf('=');
        return eqIndex >= 0 ? firstPart[(eqIndex + 1)..].Trim() : firstPart.Trim();
    }

    private static string EscapeLdapFilterValue(string value) =>
        value.Replace("\\", "\\5c").Replace("*", "\\2a").Replace("(", "\\28").Replace(")", "\\29").Replace("\0", "\\00");
}

internal static class CollectionExtensions
{
    public static void RemoveWhere<T>(this ICollection<T> collection, Func<T, bool> predicate)
    {
        foreach (var item in collection.Where(predicate).ToList())
            collection.Remove(item);
    }
}
