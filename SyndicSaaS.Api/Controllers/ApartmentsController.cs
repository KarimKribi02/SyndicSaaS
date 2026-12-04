using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SyndicSaaS.Api.Data;
using SyndicSaaS.Api.DTOs;
using SyndicSaaS.Api.Models;

namespace SyndicSaaS.Api.Controllers;

[Route("api/apartments")]
[Authorize]
public class ApartmentsController(AppDbContext db) : BaseApiController
{
    [HttpGet]
    public async Task<ActionResult<List<ApartmentDto>>> GetAll()
    {
        var rid = ResidenceId;
        var list = await db.Apartments
            .Where(a => a.ResidenceId == rid)
            .OrderBy(a => a.Floor).ThenBy(a => a.Number)
            .Select(a => new ApartmentDto(a.Id, a.Number, a.Floor, a.ResidentId, a.Resident != null ? a.Resident.FullName : null))
            .ToListAsync();
        return Ok(list);
    }

    [HttpPost]
    public async Task<ActionResult<ApartmentDto>> Create(CreateApartmentRequest req)
    {
        if (!await ValidResident(req.ResidentId)) return BadRequest(new { message = "Résident invalide." });
        var apt = new Apartment { Number = req.Number, Floor = req.Floor, ResidentId = req.ResidentId, ResidenceId = ResidenceId };
        db.Apartments.Add(apt);
        await db.SaveChangesAsync();
        return Ok(new ApartmentDto(apt.Id, apt.Number, apt.Floor, apt.ResidentId, null));
    }

    [HttpPost("bulk")]
    public async Task<ActionResult<List<ApartmentDto>>> Bulk(BulkApartmentsRequest req)
    {
        if (req.Apartments.Count == 0) return BadRequest(new { message = "Liste vide." });
        foreach (var r in req.Apartments.Select(a => a.ResidentId).Distinct())
            if (!await ValidResident(r)) return BadRequest(new { message = "Résident invalide." });

        var entities = req.Apartments
            .Select(a => new Apartment { Number = a.Number, Floor = a.Floor, ResidentId = a.ResidentId, ResidenceId = ResidenceId })
            .ToList();
        db.Apartments.AddRange(entities);
        await db.SaveChangesAsync();
        return Ok(entities.Select(a => new ApartmentDto(a.Id, a.Number, a.Floor, a.ResidentId, null)).ToList());
    }

    [HttpPost("{id:int}/assign-resident")]
    [Authorize(Roles = "Syndic")]
    public async Task<ActionResult<ApartmentDto>> AssignResident(int id, AssignResidentRequest req)
    {
        var rid = ResidenceId;
        var apt = await db.Apartments.FirstOrDefaultAsync(a => a.Id == id && a.ResidenceId == rid);
        if (apt is null)
            return NotFound(new { message = "Appartement introuvable dans votre résidence." });

        var email = req.Email.Trim().ToLowerInvariant();
        if (await db.Users.AnyAsync(u => u.Email == email))
            return Conflict(new { message = "Cet email est déjà utilisé." });

        var resident = new User
        {
            FullName = req.FullName.Trim(),
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.Password),
            Role = "Resident",
            ResidenceId = rid
        };

        db.Users.Add(resident);
        apt.Resident = resident;
        await db.SaveChangesAsync();

        return Ok(new ApartmentDto(apt.Id, apt.Number, apt.Floor, resident.Id, resident.FullName));
    }

    private async Task<bool> ValidResident(int? residentId) =>
        residentId is null || await db.Users.AnyAsync(u => u.Id == residentId && u.ResidenceId == ResidenceId);
}

