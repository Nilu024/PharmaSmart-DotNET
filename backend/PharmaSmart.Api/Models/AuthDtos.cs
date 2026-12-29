using System.ComponentModel.DataAnnotations;

namespace PharmaSmart.Api.Models;

public record RegisterRequest(
    [Required, StringLength(100)] string FullName,
    [Required, EmailAddress, StringLength(200)] string Email,
    [Required, StringLength(100, MinimumLength = 8)] string Password);

public record LoginRequest([Required, EmailAddress] string Email, [Required] string Password);

public record ChangePasswordRequest(
    [Required] string CurrentPassword,
    [Required, StringLength(100, MinimumLength = 12)] string NewPassword);

public record UserDto(long Id, string FullName, string Email, string Role);

public record AuthResponse(string Token, UserDto User);
