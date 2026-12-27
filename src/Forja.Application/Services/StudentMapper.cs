using Forja.Application.DTOs;
using Forja.Domain.Entities;

namespace Forja.Application.Services;

public static class StudentMapper
{
    public static StudentDto ToDto(Student student, bool hasPortalAccess) =>
        new(
            student.Id,
            student.FullName,
            student.Email,
            student.WhatsApp,
            student.BirthDate,
            student.Goal,
            student.HealthNotes,
            student.PlanName,
            student.MonthlyFee,
            student.PaymentDueDay,
            student.IsActive,
            hasPortalAccess,
            student.CreatedAt);
}
