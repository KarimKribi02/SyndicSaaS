using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SyndicSaaS.Api.Data;
using SyndicSaaS.Api.DTOs;
using SyndicSaaS.Api.Models;

namespace SyndicSaaS.Api.Controllers;

[Route("api/tickets")]
[Authorize]
public class TicketsController(AppDbContext db) : BaseApiController
{
    private static readonly string[] AllowedStatuses = ["Open", "InProgress", "Resolved"];

    [HttpGet]
    public async Task<ActionResult<List<TicketDto>>> GetAll()
    {
        var rid = ResidenceId;
        var query = db.Tickets.Where(t => t.ResidenceId == rid);

        if (CurrentRole == "Resident")
            query = query.Where(t => t.Apartment != null && t.Apartment.ResidentId == CurrentUserId);

        var list = await query
            .OrderByDescending(t => t.CreatedAt)
            .ThenByDescending(t => t.Id)
            .Select(t => new TicketDto(
                t.Id,
                t.Title,
                t.Description,
                t.Status,
                t.CreatedAt,
                t.ApartmentId,
                t.Apartment != null ? t.Apartment.Number : string.Empty))
            .ToListAsync();

        return Ok(list);
    }

    [HttpPost]
    public async Task<ActionResult<TicketDto>> Create(CreateTicketRequest req)
    {
        var rid = ResidenceId;
        Apartment? apartment;

        if (CurrentRole == "Resident")
        {
            apartment = await db.Apartments
                .FirstOrDefaultAsync(a => a.ResidenceId == rid && a.ResidentId == CurrentUserId);
            if (apartment is null)
                return BadRequest(new { message = "Aucun appartement associé à votre compte." });
        }
        else
        {
            if (req.ApartmentId is null)
                return BadRequest(new { message = "ApartmentId est requis." });

            apartment = await db.Apartments
                .FirstOrDefaultAsync(a => a.Id == req.ApartmentId.Value && a.ResidenceId == rid);
            if (apartment is null)
                return NotFound(new { message = "Appartement introuvable dans votre résidence." });
        }

        var ticket = new Ticket
        {
            Title = req.Title.Trim(),
            Description = req.Description.Trim(),
            Status = "Open",
            CreatedAt = DateTime.UtcNow,
            ApartmentId = apartment.Id,
            ResidenceId = rid
        };

        db.Tickets.Add(ticket);
        await db.SaveChangesAsync();

        return Ok(new TicketDto(ticket.Id, ticket.Title, ticket.Description, ticket.Status, ticket.CreatedAt, apartment.Id, apartment.Number));
    }

    [HttpPatch("{id:int}/status")]
    [Authorize(Roles = "Syndic")]
    public async Task<ActionResult<TicketDto>> UpdateStatus(int id, UpdateTicketStatusRequest req)
    {
        if (!AllowedStatuses.Contains(req.Status))
            return BadRequest(new { message = "Statut invalide (Open, InProgress, Resolved)." });

        var ticket = await db.Tickets
            .Include(t => t.Apartment)
            .FirstOrDefaultAsync(t => t.Id == id && t.ResidenceId == ResidenceId);

        if (ticket is null)
            return NotFound(new { message = "Ticket introuvable." });

        ticket.Status = req.Status;
        await db.SaveChangesAsync();

        return Ok(new TicketDto(
            ticket.Id,
            ticket.Title,
            ticket.Description,
            ticket.Status,
            ticket.CreatedAt,
            ticket.ApartmentId,
            ticket.Apartment?.Number ?? string.Empty));
    }
}

