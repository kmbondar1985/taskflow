namespace TaskFlow.Infrastructure.Auth;

public class LdapOptions
{
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 389;
    public bool UseSsl { get; set; }
    public string BaseDn { get; set; } = string.Empty;
    public string BindDn { get; set; } = string.Empty;
    public string BindPassword { get; set; } = string.Empty;
    public string UserSearchFilter { get; set; } = "(&(objectClass=person)(uid={0}))";
    public string UsernameAttribute { get; set; } = "uid";
    public string EmailAttribute { get; set; } = "mail";
    public string DisplayNameAttribute { get; set; } = "cn";
    public string IdAttribute { get; set; } = "entryUUID";
    public string MemberOfAttribute { get; set; } = "memberOf";
    public List<string> AdminGroups { get; set; } = new();
}

public class JwtOptions
{
    public string SecretKey { get; set; } = string.Empty;
    public string Issuer { get; set; } = "TaskFlow.OnPrem";
    public string Audience { get; set; } = "TaskFlow.Client";
    public int ExpirationMinutes { get; set; } = 480;
}
