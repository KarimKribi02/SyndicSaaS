using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SyndicSaaS.Api.Data;
using SyndicSaaS.Api.DTOs;
using SyndicSaaS.Api.Models;

namespace SyndicSaaS.Api.Controllers;

[Route("api/expenses")]
[Authorize]
public class ExpensesController(AppDbContext db, IWebHostEnvironment env) : BaseApiController
{
    [HttpGet]
    public async Task<ActionResult<List<ExpenseDto>>> GetAll()
    {
        var rid = ResidenceId;
        var list = await db.Expenses
            .Where(e => e.ResidenceId == rid)
            .OrderByDescending(e => e.ExpenseDate)
            .ThenByDescending(e => e.Id)
            .Select(e => new ExpenseDto(e.Id, e.Title, e.Category, e.Amount, e.ExpenseDate, e.ReceiptImageUrl))
            .ToListAsync();
        return Ok(list);
    }

    [HttpPost]
    [Authorize(Roles = "Syndic")]
    public async Task<ActionResult<ExpenseDto>> Create([FromForm] CreateExpenseRequest req)
    {
        string? receiptUrl = null;
        if (req.ReceiptFile is { Length: > 0 })
        {
            var uploadsDir = Path.Combine(env.ContentRootPath, "wwwroot", "uploads");
            Directory.CreateDirectory(uploadsDir);

            var ext = Path.GetExtension(req.ReceiptFile.FileName);
            var fileName = $"{Guid.NewGuid()}{ext}";
            var fullPath = Path.Combine(uploadsDir, fileName);

            await using var stream = new FileStream(fullPath, FileMode.Create);
            await req.ReceiptFile.CopyToAsync(stream);
            receiptUrl = $"/uploads/{fileName}";
        }

        var expense = new Expense
        {
            Title = req.Title.Trim(),
            Category = req.Category.Trim(),
            Amount = req.Amount,
            ExpenseDate = req.ExpenseDate ?? DateTime.UtcNow,
            ReceiptImageUrl = receiptUrl,
            ResidenceId = ResidenceId
        };

        db.Expenses.Add(expense);
        await db.SaveChangesAsync();

        return Ok(new ExpenseDto(expense.Id, expense.Title, expense.Category, expense.Amount, expense.ExpenseDate, expense.ReceiptImageUrl));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Syndic")]
    public async Task<IActionResult> Delete(int id)
    {
        var expense = await db.Expenses.FirstOrDefaultAsync(e => e.Id == id && e.ResidenceId == ResidenceId);
        if (expense is null)
            return NotFound(new { message = "Dépense introuvable." });

        if (!string.IsNullOrWhiteSpace(expense.ReceiptImageUrl))
        {
            var fileName = Path.GetFileName(expense.ReceiptImageUrl);
            var fullPath = Path.Combine(env.ContentRootPath, "wwwroot", "uploads", fileName);
            if (System.IO.File.Exists(fullPath))
                System.IO.File.Delete(fullPath);
        }

        db.Expenses.Remove(expense);
        await db.SaveChangesAsync();
        return NoContent();
    }
}

