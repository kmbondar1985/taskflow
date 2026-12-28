using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskFlow.Infrastructure.Auth;

namespace TaskFlow.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly LdapAuthService _authService;

    public AuthController(LdapAuthService authService)
    {
        _authService = authService;
    }

    public record LoginRequest(string Username, string Password);

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken ct)
    {
        var result = await _authService.AuthenticateAsync(request.Username, request.Password, ct);
        if (result == null)
            return Unauthorized(new { message = "Неверный логин или пароль" });

        return Ok(result);
    }

    [HttpGet("me")]
    [Authorize]
    public IActionResult Me()
    {
        return Ok(new
        {
            Id = User.FindFirstValue(ClaimTypes.NameIdentifier),
            Username = User.Identity?.Name,
            Email = User.FindFirstValue(ClaimTypes.Email),
            DisplayName = User.FindFirstValue("display_name"),
            IsSystemAdmin = User.FindFirstValue("is_system_admin") == "true",
            Roles = User.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList()
        });
    }
}
