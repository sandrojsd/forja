using FluentAssertions;
using Forja.Domain.Entities;
using Forja.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Forja.Tests;

public class MultiTenantIsolationTests
{
    [Fact]
    public async Task Global_query_filter_isolates_students_by_tenant()
    {
        var (db, tenantContext, hasher) = TestHelpers.CreateDb();
        var tenantA = TestHelpers.CreateTenant("A", "a");
        var tenantB = TestHelpers.CreateTenant("B", "b");
        db.Tenants.AddRange(tenantA, tenantB);
        db.Students.Add(TestHelpers.CreateStudent(tenantA, "Aluno A"));
        db.Students.Add(TestHelpers.CreateStudent(tenantB, "Aluno B"));
        await db.SaveChangesAsync();

        tenantContext.Set(tenantA.Id, Guid.NewGuid(), UserRole.Personal.ToString());
        var visible = await db.Students.ToListAsync();

        visible.Should().HaveCount(1);
        visible[0].FullName.Should().Be("Aluno A");
        visible[0].TenantId.Should().Be(tenantA.Id);
    }

    [Fact]
    public async Task IgnoreQueryFilters_can_see_all_tenants()
    {
        var (db, _, _) = TestHelpers.CreateDb();
        var tenantA = TestHelpers.CreateTenant("A", "a");
        var tenantB = TestHelpers.CreateTenant("B", "b");
        db.Tenants.AddRange(tenantA, tenantB);
        db.Students.Add(TestHelpers.CreateStudent(tenantA, "Aluno A"));
        db.Students.Add(TestHelpers.CreateStudent(tenantB, "Aluno B"));
        await db.SaveChangesAsync();

        var all = await db.Students.IgnoreQueryFilters().ToListAsync();
        all.Should().HaveCount(2);
    }

    [Fact]
    public async Task Payments_are_isolated_per_tenant()
    {
        var (db, tenantContext, _) = TestHelpers.CreateDb();
        var tenantA = TestHelpers.CreateTenant("A", "a");
        var tenantB = TestHelpers.CreateTenant("B", "b");
        var studentA = TestHelpers.CreateStudent(tenantA, "Aluno A");
        var studentB = TestHelpers.CreateStudent(tenantB, "Aluno B");
        db.Tenants.AddRange(tenantA, tenantB);
        db.Students.AddRange(studentA, studentB);
        db.Payments.AddRange(
            new Payment
            {
                TenantId = tenantA.Id,
                StudentId = studentA.Id,
                CompetenceYear = 2026,
                CompetenceMonth = 12,
                Amount = 100,
                DueDate = new DateOnly(2026, 12, 5),
                Status = PaymentStatus.Pendente
            },
            new Payment
            {
                TenantId = tenantB.Id,
                StudentId = studentB.Id,
                CompetenceYear = 2026,
                CompetenceMonth = 12,
                Amount = 200,
                DueDate = new DateOnly(2026, 12, 5),
                Status = PaymentStatus.Pendente
            });
        await db.SaveChangesAsync();

        tenantContext.Set(tenantB.Id, Guid.NewGuid(), UserRole.Personal.ToString());
        var payments = await db.Payments.ToListAsync();
        payments.Should().HaveCount(1);
        payments[0].Amount.Should().Be(200);
    }
}
