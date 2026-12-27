namespace Forja.Application.DTOs;

public record StudentDto(
    Guid Id,
    string FullName,
    string? Email,
    string WhatsApp,
    DateOnly BirthDate,
    string? Goal,
    string? HealthNotes,
    string PlanName,
    decimal MonthlyFee,
    int PaymentDueDay,
    bool IsActive,
    bool HasPortalAccess,
    DateTime CreatedAt);

public record CreateStudentRequest(
    string FullName,
    string? Email,
    string WhatsApp,
    DateOnly BirthDate,
    string? Goal,
    string? HealthNotes,
    string PlanName,
    decimal MonthlyFee,
    int PaymentDueDay,
    bool IsActive = true);

public record UpdateStudentRequest(
    string FullName,
    string? Email,
    string WhatsApp,
    DateOnly BirthDate,
    string? Goal,
    string? HealthNotes,
    string PlanName,
    decimal MonthlyFee,
    int PaymentDueDay,
    bool IsActive);

public record ProvisionStudentLoginRequest(string Email, string Password);

public record ProvisionStudentLoginResponse(Guid StudentId, string Email, string Message);
