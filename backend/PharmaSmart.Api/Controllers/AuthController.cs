using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using PharmaSmart.Api.Data;
using PharmaSmart.Api.Models;
using PharmaSmart.Api.Services;

namespace PharmaSmart.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(AppDbContext db, TokenService tokens) : ControllerBase
{
    private readonly PasswordHasher<User> _hasher = new();

    [HttpPost("register"), EnableRateLimiting("auth")]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest req)
    {
        var email = req.Email.Trim().ToLowerInvariant();
        if (await db.Users.AnyAsync(u => u.Email == email))
            return Conflict(new { message = "An account with this email already exists." });

        var user = new User { FullName = req.FullName.Trim(), Email = email };
        user.PasswordHash = _hasher.HashPassword(user, req.Password);
        db.Users.Add(user);
        await db.SaveChangesAsync();
        var cashierRole = await db.Roles.SingleAsync(role => role.RoleName == "Cashier");
        db.UserRoles.Add(new UserRole { UserId = user.Id, RoleId = cashierRole.Id });
        await db.SaveChangesAsync();
        return new AuthResponse(tokens.Create(user), ToDto(user));
    }

    [HttpPost("login"), EnableRateLimiting("auth")]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest req)
    {
        var email = req.Email.Trim().ToLowerInvariant();
        var user = await db.Users.SingleOrDefaultAsync(u => u.Email == email);
        if (user is null || user.Status != "Active"
            || _hasher.VerifyHashedPassword(user, user.PasswordHash, req.Password)
                == PasswordVerificationResult.Failed)
            return Unauthorized(new { message = "Email or password is incorrect." });

        return new AuthResponse(tokens.Create(user), ToDto(user));
    }

    [HttpGet("me"), Authorize]
    public async Task<ActionResult<UserDto>> Me()
    {
        var id = long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var user = await db.Users.FindAsync(id);
        return user is null ? Unauthorized() : ToDto(user);
    }

    [HttpPost("change-password"), Authorize]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        var id = long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var user = await db.Users.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (user is null || user.Status != "Active")
            return Unauthorized();
        if (_hasher.VerifyHashedPassword(user, user.PasswordHash, request.CurrentPassword)
            == PasswordVerificationResult.Failed)
            return BadRequest(new { message = "Current password is incorrect." });

        user.PasswordHash = _hasher.HashPassword(user, request.NewPassword);
        user.UpdatedAt = DateTime.UtcNow;
        AuditTrail.Record(db, id, "Change password", "User", id, HttpContext.Connection.RemoteIpAddress?.ToString(),
            new { PasswordChanged = true });
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private static UserDto ToDto(User u) => new(u.Id, u.FullName, u.Email, u.Role);
}
