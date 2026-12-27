using Forja.Application.Abstractions;
using Forja.Application.Common;
using Forja.Application.DTOs;
using Forja.Domain.Entities;
using Forja.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Forja.Application.Services;

public class PaymentService
{
    private readonly IApplicationDbContext _db;
    private readonly ITenantContext _tenantContext;

    public PaymentService(IApplicationDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<GeneratePaymentsResponse> GenerateMonthlyAsync(
        GeneratePaymentsRequest request,
        CancellationToken ct = default)
    {
        if (request.Month is < 1 or > 12)
        {
            throw new ArgumentException("Mês inválido.");
        }

        var tenantId = RequireTenantId();
        var tenant = await _db.Tenants.IgnoreQueryFilters().FirstAsync(t => t.Id == tenantId, ct);
        var today = TenantTimeHelper.TodayInTimeZone(tenant.TimeZoneId);

        var activeStudents = await _db.Students
            .Where(s => s.IsActive)
            .ToListAsync(ct);

        var existingKeys = await _db.Payments
            .Where(p => p.CompetenceYear == request.Year && p.CompetenceMonth == request.Month)
            .Select(p => p.StudentId)
            .ToListAsync(ct);
        var existingSet = existingKeys.ToHashSet();

        var created = 0;
        var skipped = 0;

        foreach (var student in activeStudents)
        {
            if (existingSet.Contains(student.Id))
            {
                skipped++;
                continue;
            }

            var dueDay = Math.Min(student.PaymentDueDay, DateTime.DaysInMonth(request.Year, request.Month));
            var dueDate = new DateOnly(request.Year, request.Month, dueDay);
            var status = PaymentStatusCalculator.Resolve(PaymentStatus.Pendente, dueDate, today, null);

            _db.Payments.Add(new Payment
            {
                TenantId = tenantId,
                StudentId = student.Id,
                CompetenceYear = request.Year,
                CompetenceMonth = request.Month,
                Amount = student.MonthlyFee,
                DueDate = dueDate,
                Status = status
            });
            created++;
        }

        await _db.SaveChangesAsync(ct);
        _ = tenant;
        return new GeneratePaymentsResponse(created, skipped, request.Year, request.Month);
    }

    public async Task<IReadOnlyList<PaymentDto>> ListAsync(
        int? year,
        int? month,
        PaymentStatus? status,
        CancellationToken ct = default)
    {
        var tenant = await GetCurrentTenantAsync(ct);
        var today = TenantTimeHelper.TodayInTimeZone(tenant.TimeZoneId);

        var query = _db.Payments.Include(p => p.Student).AsQueryable();

        if (year.HasValue)
        {
            query = query.Where(p => p.CompetenceYear == year.Value);
        }

        if (month.HasValue)
        {
            query = query.Where(p => p.CompetenceMonth == month.Value);
        }

        var payments = await query
            .OrderBy(p => p.DueDate)
            .ThenBy(p => p.Student.FullName)
            .ToListAsync(ct);

        foreach (var payment in payments)
        {
            var resolved = PaymentStatusCalculator.Resolve(payment.Status, payment.DueDate, today, payment.PaidAt);
            if (resolved != payment.Status)
            {
                payment.Status = resolved;
                payment.UpdatedAt = DateTime.UtcNow;
            }
        }

        await _db.SaveChangesAsync(ct);

        var dtos = payments.Select(p => ToDto(p, tenant.Name)).AsEnumerable();
        if (status.HasValue)
        {
            dtos = dtos.Where(p => p.Status == status.Value);
        }

        return dtos.ToList();
    }

    public async Task<PaymentSummaryDto> GetSummaryAsync(int year, int month, CancellationToken ct = default)
    {
        var payments = await ListAsync(year, month, null, ct);
        return new PaymentSummaryDto(
            payments.Sum(p => p.Amount),
            payments.Where(p => p.Status == PaymentStatus.Pago).Sum(p => p.Amount),
            payments.Where(p => p.Status == PaymentStatus.Pendente).Sum(p => p.Amount),
            payments.Where(p => p.Status == PaymentStatus.Atrasado).Sum(p => p.Amount),
            payments.Count);
    }

    public async Task<PaymentDto?> MarkAsPaidAsync(
        Guid paymentId,
        MarkPaymentPaidRequest request,
        CancellationToken ct = default)
    {
        var payment = await _db.Payments
            .Include(p => p.Student)
            .FirstOrDefaultAsync(p => p.Id == paymentId, ct);

        if (payment is null)
        {
            return null;
        }

        payment.PaidAt = DateTime.UtcNow;
        payment.PaymentMethod = request.PaymentMethod;
        payment.Status = PaymentStatus.Pago;
        payment.Notes = request.Notes?.Trim();
        payment.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        var tenant = await GetCurrentTenantAsync(ct);
        return ToDto(payment, tenant.Name);
    }

    private PaymentDto ToDto(Payment payment, string trainerName) =>
        new(
            payment.Id,
            payment.StudentId,
            payment.Student.FullName,
            payment.Student.WhatsApp,
            payment.CompetenceYear,
            payment.CompetenceMonth,
            payment.Amount,
            payment.DueDate,
            payment.PaidAt,
            payment.PaymentMethod,
            payment.Status,
            payment.Notes,
            WhatsAppHelper.BuildBillingReminderUrl(
                payment.Student.WhatsApp,
                payment.Student.FullName,
                trainerName,
                payment.Amount,
                payment.CompetenceMonth,
                payment.CompetenceYear));

    private async Task<Tenant> GetCurrentTenantAsync(CancellationToken ct)
    {
        var tenantId = RequireTenantId();
        return await _db.Tenants.IgnoreQueryFilters().FirstAsync(t => t.Id == tenantId, ct);
    }

    private Guid RequireTenantId() =>
        _tenantContext.TenantId ?? throw new InvalidOperationException("Tenant não resolvido.");
}
