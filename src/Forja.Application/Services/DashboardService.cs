using Forja.Application.Abstractions;
using Forja.Application.Common;
using Forja.Application.DTOs;
using Forja.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Forja.Application.Services;

public class DashboardService
{
    private readonly IApplicationDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly PaymentService _paymentService;

    public DashboardService(
        IApplicationDbContext db,
        ITenantContext tenantContext,
        PaymentService paymentService)
    {
        _db = db;
        _tenantContext = tenantContext;
        _paymentService = paymentService;
    }

    public async Task<DashboardSummaryDto> GetSummaryAsync(CancellationToken ct = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var activeStudents = await _db.Students.CountAsync(s => s.IsActive, ct);
        var summary = await _paymentService.GetSummaryAsync(today.Year, today.Month, ct);
        var birthdays = await GetBirthdaysAsync(ct);

        return new DashboardSummaryDto(
            activeStudents,
            summary.Recebido,
            summary.AReceber,
            summary.Atrasado,
            birthdays.Today.Count,
            birthdays.Next7Days.Count,
            birthdays.ThisMonth.Count);
    }

    public async Task<BirthdaysResponse> GetBirthdaysAsync(CancellationToken ct = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var tenantId = _tenantContext.TenantId ?? throw new InvalidOperationException("Tenant não resolvido.");
        var tenant = await _db.Tenants.IgnoreQueryFilters().FirstAsync(t => t.Id == tenantId, ct);

        var students = await _db.Students
            .Where(s => s.IsActive)
            .OrderBy(s => s.FullName)
            .ToListAsync(ct);

        BirthdayStudentDto Map(Domain.Entities.Student s) =>
            new(
                s.Id,
                s.FullName,
                s.WhatsApp,
                s.BirthDate,
                BirthdayHelper.DaysUntilBirthday(s.BirthDate, today),
                WhatsAppHelper.BuildBirthdayUrl(s.WhatsApp, s.FullName, tenant.Name));

        var todayList = BirthdayHelper.FilterBirthdays(students, today, BirthdayWindow.Today)
            .Select(Map)
            .OrderBy(s => s.FullName)
            .ToList();

        var next7 = BirthdayHelper.FilterBirthdays(students, today, BirthdayWindow.Next7Days)
            .Select(Map)
            .OrderBy(s => s.DaysUntil)
            .ThenBy(s => s.FullName)
            .ToList();

        var month = BirthdayHelper.FilterBirthdays(students, today, BirthdayWindow.CurrentMonth)
            .Select(Map)
            .OrderBy(s => s.BirthDate.Day)
            .ThenBy(s => s.FullName)
            .ToList();

        return new BirthdaysResponse(todayList, next7, month);
    }
}
