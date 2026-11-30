using System.ComponentModel.DataAnnotations;

namespace GameNewsHub.Contracts.Auth;

public class ResetPasswordDto
{
    [Required] public int UserId { get; set; }
    [Required] public string Token { get; set; } = string.Empty;
    [Required] public string Password { get; set; } = string.Empty;
}

public class ChangePasswordDto
{
    public string? OldPassword { get; set; }
    [Required] public string NewPassword { get; set; } = string.Empty;
}
