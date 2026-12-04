using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SyndicSaaS.Api.Data;
using SyndicSaaS.Api.DTOs;
using SyndicSaaS.Api.Models;
using SyndicSaaS.Api.Services;

namespace SyndicSaaS.Api.Controllers;

[Route("api/auth")]
public class AuthController(AppDbContext db, ITokenService tokens) : BaseApiController
{
    [HttpPost("register-syndic")]
    public async Task<ActionResult<AuthResponse>> RegisterSyndic(RegisterSyndicRequest req)
    {
        var email = req.Email.Trim().ToLowerInvariant();
        if (await db.Users.AnyAsync(u => u.Email == email))
            return Conflict(new { message = "Cet email est déjà utilisé." });

        await using var tx = await db.Database.BeginTransactionAsync();
        var residence = new Residence
        {
            Name = req.ResidenceName,
            Address = req.Address ?? string.Empty,
            DefaultMonthlyFee = req.DefaultMonthlyFee,
        };
        db.Residences.Add(residence);
        await db.SaveChangesAsync();

        var user = new User
        {
            FullName = req.FullName,
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.Password),
            Role = "Syndic",
            ResidenceId = residence.Id,
        };
        db.Users.Add(user);
        await db.SaveChangesAsync();
        await tx.CommitAsync();

        return Ok(new AuthResponse(tokens.CreateToken(user), user.Role, residence.Id, user.FullName, residence.Name));
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest req)
    {
        var email = req.Email.Trim().ToLowerInvariant();
        var user = await db.Users.Include(u => u.Residence).FirstOrDefaultAsync(u => u.Email == email);
        if (user is null || !BCrypt.Net.BCrypt.Verify(req.Password, user.PasswordHash))
            return Unauthorized(new { message = "Identifiants invalides." });

        return Ok(new AuthResponse(tokens.CreateToken(user), user.Role, user.ResidenceId, user.FullName, user.Residence?.Name ?? string.Empty));
    }
}

