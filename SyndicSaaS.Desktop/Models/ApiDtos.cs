namespace SyndicSaaS.Desktop.Models;

public class LoginRequest
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public class RegisterSyndicRequest
{
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string ResidenceName { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public decimal DefaultMonthlyFee { get; set; }
}

public class AuthResponse
{
    public string Token { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public int ResidenceId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string ResidenceName { get; set; } = string.Empty;
}

public class DashboardSummaryDto
{
    public decimal TotalCollected { get; set; }
    public decimal TotalExpenses { get; set; }
    public decimal CurrentBalance { get; set; }
    public double CollectionRate { get; set; }
    public int OpenTicketsCount { get; set; }
    public List<MonthlyStatDto> MonthlyStats { get; set; } = new();
}

public class MonthlyStatDto
{
    public int Month { get; set; }
    public decimal Income { get; set; }
    public decimal Expense { get; set; }
}

public class ApartmentDto
{
    public int Id { get; set; }
    public string Number { get; set; } = string.Empty;
    public int Floor { get; set; }
    public int? ResidentId { get; set; }
    public string? ResidentName { get; set; }
}

public class ExpenseDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public DateTime ExpenseDate { get; set; }
    public string? ReceiptImageUrl { get; set; }
}

public class TicketDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public int ApartmentId { get; set; }
    public string? ApartmentNumber { get; set; }
}