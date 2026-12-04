using System.ComponentModel.DataAnnotations;

namespace SyndicSaaS.Api.DTOs;

public record AssignResidentRequest(
    [Required] string FullName,
    [Required, EmailAddress] string Email,
    [Required, MinLength(6)] string Password);

public class CreateExpenseRequest
{
    [Required] public string Title { get; set; } = string.Empty;
    [Required] public string Category { get; set; } = string.Empty;
    [Range(0.01, double.MaxValue)] public decimal Amount { get; set; }
    public DateTime? ExpenseDate { get; set; }
    public IFormFile? ReceiptFile { get; set; }
}

public record ExpenseDto(
    int Id,
    string Title,
    string Category,
    decimal Amount,
    DateTime ExpenseDate,
    string? ReceiptImageUrl);

public record CreateTicketRequest(
    [Required] string Title,
    [Required] string Description,
    int? ApartmentId);

public record UpdateTicketStatusRequest([Required] string Status);

public record TicketDto(
    int Id,
    string Title,
    string Description,
    string Status,
    DateTime CreatedAt,
    int ApartmentId,
    string ApartmentNumber);

public record MonthlyStatDto(int Month, decimal Income, decimal Expense);

public record DashboardSummaryDto(
    decimal TotalCollected,
    decimal TotalExpenses,
    decimal CurrentBalance,
    decimal CollectionRate,
    int OpenTicketsCount,
    List<MonthlyStatDto> MonthlyStats);

