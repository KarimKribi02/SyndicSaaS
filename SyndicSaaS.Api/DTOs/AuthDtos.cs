using System.ComponentModel.DataAnnotations;

namespace SyndicSaaS.Api.DTOs;

public record RegisterSyndicRequest(
    [Required] string FullName,
    [Required, EmailAddress] string Email,
    [Required, MinLength(6)] string Password,
    [Required] string ResidenceName,
    string? Address,
    decimal DefaultMonthlyFee);

public record LoginRequest(
    [Required, EmailAddress] string Email,
    [Required] string Password);

public record AuthResponse(string Token, string Role, int ResidenceId, string FullName, string ResidenceName);

