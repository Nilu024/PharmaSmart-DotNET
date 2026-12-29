using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmaSmart.Api.Data;
using PharmaSmart.Api.Models;
using PharmaSmart.Api.Services;

namespace PharmaSmart.Api.Controllers;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/users")]
public class UsersController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetUsers(CancellationToken cancellationToken) =>
        Ok(await db.Users.AsNoTracking().OrderBy(user => user.FullName)
            .Select(user => new
            {
                user.Id, user.FullName, user.Email, user.Phone,
                user.Role, user.Status, user.CreatedAt, user.UpdatedAt
            }).ToListAsync(cancellationToken));

    [HttpGet("roles")]
    public async Task<IActionResult> GetRoles(CancellationToken cancellationToken) =>
        Ok(await db.Roles.AsNoTracking().OrderBy(role => role.RoleName)
            .Select(role => new { role.Id, role.RoleName, role.Description })
            .ToListAsync(cancellationToken));

    [HttpPut("{id:long}")]
    public async Task<IActionResult> UpdateUser(long id, UserUpdateRequest request, CancellationToken cancellationToken)
    {
        var fullName = request.FullName?.Trim();
        if (string.IsNullOrWhiteSpace(fullName) || fullName.Length > 100)
            return BadRequest(new { message = "Full name is required and must be 100 characters or fewer." });
        if (request.Status is not ("Active" or "Inactive"))
            return BadRequest(new { message = "Account status must be Active or Inactive." });
        var role = await db.Roles.FirstOrDefaultAsync(item => item.RoleName == request.Role, cancellationToken);
        if (role is null)
            return BadRequest(new { message = "Choose one of the configured application roles." });
        var user = await db.Users.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (user is null)
            return NotFound();

        var currentUserId = long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        if (id == currentUserId && (role.RoleName != "Admin" || request.Status != "Active")
            && !await db.Users.AnyAsync(item => item.Id != id && item.Role == "Admin" && item.Status == "Active", cancellationToken))
            return Conflict(new { message = "Keep at least one other active administrator before changing your own account." });

        var previous = new { user.FullName, user.Phone, user.Role, user.Status };
        user.FullName = fullName;
        user.Phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim();
        user.Role = role.RoleName;
        user.Status = request.Status;
        user.UpdatedAt = DateTime.UtcNow;

        var oldRoles = await db.UserRoles.Where(item => item.UserId == user.Id).ToListAsync(cancellationToken);
        db.UserRoles.RemoveRange(oldRoles);
        db.UserRoles.Add(new UserRole { UserId = user.Id, RoleId = role.Id });
        AuditTrail.Record(db, currentUserId, "Update user", "User", user.Id,
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            new { user.FullName, user.Phone, user.Role, user.Status }, previous);
        await db.SaveChangesAsync(cancellationToken);
        return Ok(new { user.Id, user.FullName, user.Email, user.Phone, user.Role, user.Status, user.UpdatedAt });
    }
}
