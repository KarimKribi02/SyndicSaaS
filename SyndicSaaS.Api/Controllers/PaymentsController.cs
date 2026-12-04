using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SyndicSaaS.Api.Data;
using SyndicSaaS.Api.DTOs;
using SyndicSaaS.Api.Models;
using SyndicSaaS.Api.Services;

namespace SyndicSaaS.Api.Controllers;

[Route("api/payments")]
[Authorize]
public class PaymentsController(AppDbContext db, IReceiptPdfService receiptPdf) : BaseApiController
{
    private static readonly string[] Methods = ["Especes", "Virement", "Cheque"];

    [HttpGet("matrix")]
    public async Task<ActionResult<List<PaymentMatrixRow>>> Matrix([FromQuery] int year)
    {
        if (year <= 0) year = DateTime.UtcNow.Year;
        var rid = ResidenceId;

        var apartments = await db.Apartments
            .Where(a => a.ResidenceId == rid)
            .OrderBy(a => a.Floor).ThenBy(a => a.Number)
            .Select(a => new { a.Id, a.Number, a.Floor, ResidentName = a.Resident != null ? a.Resident.FullName : null })
            .ToListAsync();

        var payments = await db.Payments
            .Where(p => p.ResidenceId == rid && p.Year == year)
            .ToListAsync();
        var byApt = payments.ToLookup(p => p.ApartmentId);

        var rows = apartments.Select(a => new PaymentMatrixRow(
            a.Id, a.Number, a.Floor, a.ResidentName,
            byApt[a.Id].OrderBy(p => p.Month)
                .Select(p => new PaymentCellDto(p.Id, p.Month, p.Amount, p.Method, p.PaymentDate)).ToList())).ToList();
        return Ok(rows);
    }

    [HttpPost]
    public async Task<ActionResult<PaymentCellDto>> Create(CreatePaymentRequest req)
    {
        var rid = ResidenceId;
        if (!Methods.Contains(req.Method))
            return BadRequest(new { message = "Méthode invalide (Especes, Virement, Cheque)." });

        if (!await db.Apartments.AnyAsync(a => a.Id == req.ApartmentId && a.ResidenceId == rid))
            return NotFound(new { message = "Appartement introuvable dans votre résidence." });

        if (await db.Payments.AnyAsync(p => p.ApartmentId == req.ApartmentId && p.Month == req.Month && p.Year == req.Year))
            return Conflict(new { message = "Un paiement existe déjà pour ce mois." });

        var payment = new Payment
        {
            ApartmentId = req.ApartmentId,
            Month = req.Month,
            Year = req.Year,
            Amount = req.Amount,
            Method = req.Method,
            PaymentDate = req.PaymentDate ?? DateTime.UtcNow,
            ResidenceId = rid,
        };
        db.Payments.Add(payment);
        await db.SaveChangesAsync();
        return Ok(new PaymentCellDto(payment.Id, payment.Month, payment.Amount, payment.Method, payment.PaymentDate));
    }

    [HttpGet("{id:int}/receipt")]
    public async Task<IActionResult> DownloadReceipt(int id)
    {
        var rid = ResidenceId;
        var payment = await db.Payments
            .Include(p => p.Apartment)
            .ThenInclude(a => a!.Resident)
            .FirstOrDefaultAsync(p => p.Id == id && p.ResidenceId == rid);

        if (payment is null || payment.Apartment is null)
            return NotFound(new { message = "Paiement introuvable." });

        if (CurrentRole == "Resident" && payment.Apartment.ResidentId != CurrentUserId)
            return Forbid();

        var residence = await db.Residences.FirstOrDefaultAsync(r => r.Id == rid);
        if (residence is null)
            return NotFound(new { message = "Résidence introuvable." });

        var pdfBytes = receiptPdf.GenerateReceipt(residence, payment.Apartment, payment);
        var fileName = $"recu_apt_{payment.Apartment.Number}_{payment.Month}_{payment.Year}.pdf";
        return File(pdfBytes, "application/pdf", fileName);
    }
}

