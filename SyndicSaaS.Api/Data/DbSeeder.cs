using Microsoft.EntityFrameworkCore;
using SyndicSaaS.Api.Models;

namespace SyndicSaaS.Api.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext db)
    {
        if (await db.Residences.AnyAsync())
            return;

        var year = DateTime.UtcNow.Year;

        var residence = new Residence
        {
            Name = "Résidence Al Majd - Guéliz",
            Address = "Avenue Mohammed V, Guéliz, Marrakech",
            DefaultMonthlyFee = 250m,
            CreatedAt = new DateTime(year, 1, 1, 9, 0, 0, DateTimeKind.Utc)
        };
        db.Residences.Add(residence);
        await db.SaveChangesAsync();

        var syndic = new User
        {
            FullName = "Karim Benali",
            Email = "syndic@almajd.ma",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Syndic123!"),
            Role = "Syndic",
            ResidenceId = residence.Id
        };

        var residentPasswordHash = BCrypt.Net.BCrypt.HashPassword("Resident123!");
        var residents = new List<User>
        {
            new() { FullName = "Youssef El Amrani", Email = "resident1@almajd.ma", PasswordHash = residentPasswordHash, Role = "Resident", ResidenceId = residence.Id },
            new() { FullName = "Salma Tazi", Email = "resident2@almajd.ma", PasswordHash = residentPasswordHash, Role = "Resident", ResidenceId = residence.Id },
            new() { FullName = "Omar Chraibi", Email = "resident3@almajd.ma", PasswordHash = residentPasswordHash, Role = "Resident", ResidenceId = residence.Id },
            new() { FullName = "Nadia Berrada", Email = "resident4@almajd.ma", PasswordHash = residentPasswordHash, Role = "Resident", ResidenceId = residence.Id },
        };

        db.Users.Add(syndic);
        db.Users.AddRange(residents);
        await db.SaveChangesAsync();

        var apartments = Enumerable.Range(1, 10).Select(i => new Apartment
        {
            Number = $"A{i}",
            Floor = (i - 1) / 2 + 1,
            ResidentId = i <= residents.Count ? residents[i - 1].Id : null,
            ResidenceId = residence.Id
        }).ToList();

        db.Apartments.AddRange(apartments);
        await db.SaveChangesAsync();

        string[] methods = ["Especes", "Virement", "Cheque"];
        var payments = new List<Payment>();
        for (var idx = 0; idx < apartments.Count; idx++)
        {
            // Premiers 7 appartements à jour sur les 6 mois, les autres partiellement payés
            var paidMonths = idx < 7 ? 6 : (idx == 7 ? 5 : 4);
            for (var month = 1; month <= paidMonths; month++)
            {
                payments.Add(new Payment
                {
                    ApartmentId = apartments[idx].Id,
                    Month = month,
                    Year = year,
                    Amount = residence.DefaultMonthlyFee,
                    Method = methods[(idx + month) % methods.Length],
                    PaymentDate = new DateTime(year, month, Math.Min(5 + idx, 25), 10, 0, 0, DateTimeKind.Utc),
                    ResidenceId = residence.Id
                });
            }
        }
        db.Payments.AddRange(payments);

        var expenses = new List<Expense>
        {
            new() { Title = "Nettoyage parties communes (Janvier-Mars)", Category = "Nettoyage", Amount = 1800m, ExpenseDate = new DateTime(year, 2, 10, 11, 0, 0, DateTimeKind.Utc), ResidenceId = residence.Id },
            new() { Title = "Facture électricité RADEEMA - Parties communes", Category = "Électricité", Amount = 950m, ExpenseDate = new DateTime(year, 3, 15, 14, 0, 0, DateTimeKind.Utc), ResidenceId = residence.Id },
            new() { Title = "Maintenance trimestrielle ascenseur", Category = "Ascenseur", Amount = 2400m, ExpenseDate = new DateTime(year, 4, 20, 9, 30, 0, DateTimeKind.Utc), ResidenceId = residence.Id },
            new() { Title = "Entretien jardin et éclairage cour intérieure", Category = "Entretien", Amount = 1200m, ExpenseDate = new DateTime(year, 5, 18, 16, 0, 0, DateTimeKind.Utc), ResidenceId = residence.Id },
        };
        db.Expenses.AddRange(expenses);

        var tickets = new List<Ticket>
        {
            new() { Title = "Ampoule grillée au 2ème étage", Description = "L'éclairage du palier devant l'appartement A3 ne fonctionne plus.", Status = "Open", CreatedAt = new DateTime(year, 5, 22, 18, 30, 0, DateTimeKind.Utc), ApartmentId = apartments[2].Id, ResidenceId = residence.Id },
            new() { Title = "Fuite légère au sous-sol parking", Description = "Une petite fuite d'eau a été constatée près de la place A1.", Status = "InProgress", CreatedAt = new DateTime(year, 5, 10, 9, 15, 0, DateTimeKind.Utc), ApartmentId = apartments[0].Id, ResidenceId = residence.Id },
            new() { Title = "Interphone défectueux porte principale", Description = "Le bouton d'ouverture de l'interphone bloque occasionnellement.", Status = "Resolved", CreatedAt = new DateTime(year, 4, 5, 12, 0, 0, DateTimeKind.Utc), ApartmentId = apartments[1].Id, ResidenceId = residence.Id },
        };
        db.Tickets.AddRange(tickets);

        await db.SaveChangesAsync();
    }
}

