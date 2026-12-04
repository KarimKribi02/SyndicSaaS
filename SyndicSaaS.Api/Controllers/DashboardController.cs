using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SyndicSaaS.Api.Data;
using SyndicSaaS.Api.DTOs;

namespace SyndicSaaS.Api.Controllers;

[Route("api/dashboard")]
[Authorize]
public class DashboardController(AppDbContext db) : BaseApiController
{
    [HttpGet("summary")]
    public async Task<ActionResult<DashboardSummaryDto>> GetSummary([FromQuery] int year)
    {
        if (year <= 0) year = DateTime.UtcNow.Year;
        var rid = ResidenceId;

        var totalCollected = await db.Payments
            .Where(p => p.ResidenceId == rid)
            .SumAsync(p => (decimal?)p.Amount) ?? 0m;

        var totalExpenses = await db.Expenses
            .Where(e => e.ResidenceId == rid)
            .SumAsync(e => (decimal?)e.Amount) ?? 0m;

        var currentBalance = totalCollected - totalExpenses;

        var totalApartments = await db.Apartments.CountAsync(a => a.ResidenceId == rid);
        var now = DateTime.UtcNow;
        var paidCurrentMonth = await db.Payments
            .Where(p => p.ResidenceId == rid && p.Year == now.Year && p.Month == now.Month)
            .Select(p => p.ApartmentId)
            .Distinct()
            .CountAsync();

        var collectionRate = totalApartments == 0
            ? 0m
            : Math.Round((decimal)paidCurrentMonth * 100m / totalApartments, 2);

        var openTicketsCount = await db.Tickets
            .CountAsync(t => t.ResidenceId == rid && t.Status != "Resolved");

        var incomeByMonth = await db.Payments
            .Where(p => p.ResidenceId == rid && p.Year == year)
            .GroupBy(p => p.Month)
            .Select(g => new { Month = g.Key, Total = g.Sum(p => p.Amount) })
            .ToDictionaryAsync(x => x.Month, x => x.Total);

        var expenseByMonth = await db.Expenses
            .Where(e => e.ResidenceId == rid && e.ExpenseDate.Year == year)
            .GroupBy(e => e.ExpenseDate.Month)
            .Select(g => new { Month = g.Key, Total = g.Sum(e => e.Amount) })
            .ToDictionaryAsync(x => x.Month, x => x.Total);

        var monthlyStats = Enumerable.Range(1, 12)
            .Select(m => new MonthlyStatDto(
                m,
                incomeByMonth.GetValueOrDefault(m, 0m),
                expenseByMonth.GetValueOrDefault(m, 0m)))
            .ToList();

        return Ok(new DashboardSummaryDto(
            totalCollected,
            totalExpenses,
            currentBalance,
            collectionRate,
            openTicketsCount,
            monthlyStats));
    }
}

