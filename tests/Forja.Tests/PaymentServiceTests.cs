using FluentAssertions;
using Forja.Application.Common;
using Forja.Application.DTOs;
using Forja.Domain.Enums;

namespace Forja.Tests;

public class PaymentServiceTests
{
    [Fact]
    public async Task Generate_monthly_is_idempotent()
    {
        var (db, tenantContext, hasher) = TestHelpers.CreateDb();
        var tenant = TestHelpers.CreateTenant();
        db.Tenants.Add(tenant);
        db.Students.Add(TestHelpers.CreateStudent(tenant, "A", fee: 100, dueDay: 5));
        db.Students.Add(TestHelpers.CreateStudent(tenant, "B", fee: 200, dueDay: 10));
        db.Students.Add(TestHelpers.CreateStudent(tenant, "C", fee: 150, dueDay: 5, isActive: false));
        await db.SaveChangesAsync();
        tenantContext.Set(tenant.Id, Guid.NewGuid(), UserRole.Personal.ToString());

        var (_, payments, _, _) = TestHelpers.CreateServices(db, tenantContext, hasher);
        var first = await payments.GenerateMonthlyAsync(new GeneratePaymentsRequest(2026, 12));
        var second = await payments.GenerateMonthlyAsync(new GeneratePaymentsRequest(2026, 12));

        first.Created.Should().Be(2);
        first.Skipped.Should().Be(0);
        second.Created.Should().Be(0);
        second.Skipped.Should().Be(2);

        var list = await payments.ListAsync(2026, 12, null);
        list.Should().HaveCount(2);
    }

    [Fact]
    public void Overdue_calculation_marks_past_due_as_atrasado()
    {
        var today = new DateOnly(2026, 12, 20);
        PaymentStatusCalculator.Resolve(PaymentStatus.Pendente, new DateOnly(2026, 12, 5), today, null)
            .Should().Be(PaymentStatus.Atrasado);

        PaymentStatusCalculator.Resolve(PaymentStatus.Pendente, new DateOnly(2026, 12, 25), today, null)
            .Should().Be(PaymentStatus.Pendente);

        PaymentStatusCalculator.Resolve(PaymentStatus.Pendente, new DateOnly(2026, 12, 5), today, DateTime.UtcNow)
            .Should().Be(PaymentStatus.Pago);
    }

    [Fact]
    public async Task Mark_as_paid_updates_status_and_method()
    {
        var (db, tenantContext, hasher) = TestHelpers.CreateDb();
        var tenant = TestHelpers.CreateTenant();
        var student = TestHelpers.CreateStudent(tenant);
        db.Tenants.Add(tenant);
        db.Students.Add(student);
        await db.SaveChangesAsync();
        tenantContext.Set(tenant.Id, Guid.NewGuid(), UserRole.Personal.ToString());

        var (_, payments, _, _) = TestHelpers.CreateServices(db, tenantContext, hasher);
        await payments.GenerateMonthlyAsync(new GeneratePaymentsRequest(2026, 11));
        var list = await payments.ListAsync(2026, 11, null);
        var payment = list.Single();

        var paid = await payments.MarkAsPaidAsync(payment.Id, new MarkPaymentPaidRequest(PaymentMethod.Pix, "pago via pix"));
        paid!.Status.Should().Be(PaymentStatus.Pago);
        paid.PaymentMethod.Should().Be(PaymentMethod.Pix);
        paid.PaidAt.Should().NotBeNull();
    }
}
