using System.ComponentModel.DataAnnotations;

namespace SyndicSaaS.Api.DTOs;

public record CreateApartmentRequest([Required] string Number, int Floor, int? ResidentId);

public record BulkApartmentsRequest([Required] List<CreateApartmentRequest> Apartments);

public record ApartmentDto(int Id, string Number, int Floor, int? ResidentId, string? ResidentName);

public record CreatePaymentRequest(
    int ApartmentId,
    [Range(1, 12)] int Month,
    int Year,
    [Range(0.01, double.MaxValue)] decimal Amount,
    [Required] string Method,
    DateTime? PaymentDate);

public record PaymentCellDto(int Id, int Month, decimal Amount, string Method, DateTime PaymentDate);

public record PaymentMatrixRow(int ApartmentId, string Number, int Floor, string? ResidentName, List<PaymentCellDto> Payments);

