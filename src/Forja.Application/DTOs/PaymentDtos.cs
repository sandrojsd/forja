using Forja.Domain.Enums;

namespace Forja.Application.DTOs;

public record PaymentDto(
    Guid Id,
    Guid StudentId,
    string StudentName,
    string StudentWhatsApp,
    int CompetenceYear,
    int CompetenceMonth,
    decimal Amount,
    DateOnly DueDate,
    DateTime? PaidAt,
    PaymentMethod? PaymentMethod,
    PaymentStatus Status,
    string? Notes,
    string WhatsAppReminderUrl);

public record GeneratePaymentsRequest(int Year, int Month);

public record GeneratePaymentsResponse(int Created, int Skipped, int Year, int Month);

public record MarkPaymentPaidRequest(PaymentMethod PaymentMethod, string? Notes);

public record PaymentSummaryDto(
    decimal Total,
    decimal Recebido,
    decimal AReceber,
    decimal Atrasado,
    int Count);
