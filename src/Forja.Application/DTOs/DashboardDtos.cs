namespace Forja.Application.DTOs;

public record DashboardSummaryDto(
    int ActiveStudents,
    decimal Recebido,
    decimal AReceber,
    decimal Atrasado,
    int BirthdaysToday,
    int BirthdaysNext7Days,
    int BirthdaysThisMonth);

public record BirthdayStudentDto(
    Guid Id,
    string FullName,
    string WhatsApp,
    DateOnly BirthDate,
    int DaysUntil,
    string WhatsAppUrl);

public record BirthdaysResponse(
    IReadOnlyList<BirthdayStudentDto> Today,
    IReadOnlyList<BirthdayStudentDto> Next7Days,
    IReadOnlyList<BirthdayStudentDto> ThisMonth);
