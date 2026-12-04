namespace SyndicSaaS.Api.Models;

public class Residence
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public decimal DefaultMonthlyFee { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class User
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    /// <summary>"Syndic" ou "Resident"</summary>
    public string Role { get; set; } = "Resident";
    public int ResidenceId { get; set; }
    public Residence? Residence { get; set; }
}

public class Apartment
{
    public int Id { get; set; }
    public string Number { get; set; } = string.Empty;
    public int Floor { get; set; }
    public int? ResidentId { get; set; }
    public User? Resident { get; set; }
    public int ResidenceId { get; set; }
}

public class Payment
{
    public int Id { get; set; }
    public int ApartmentId { get; set; }
    public Apartment? Apartment { get; set; }
    /// <summary>1-12</summary>
    public int Month { get; set; }
    public int Year { get; set; }
    public decimal Amount { get; set; }
    /// <summary>"Especes", "Virement" ou "Cheque"</summary>
    public string Method { get; set; } = "Especes";
    public DateTime PaymentDate { get; set; } = DateTime.UtcNow;
    public int ResidenceId { get; set; }
}

public class Expense
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public DateTime ExpenseDate { get; set; } = DateTime.UtcNow;
    public string? ReceiptImageUrl { get; set; }
    public int ResidenceId { get; set; }
}

public class Ticket
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    /// <summary>"Open", "InProgress" ou "Resolved"</summary>
    public string Status { get; set; } = "Open";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public int ApartmentId { get; set; }
    public Apartment? Apartment { get; set; }
    public int ResidenceId { get; set; }
}

