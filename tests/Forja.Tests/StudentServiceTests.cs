using FluentAssertions;
using Forja.Application.DTOs;
using Forja.Domain.Enums;

namespace Forja.Tests;

public class StudentServiceTests
{
    [Fact]
    public async Task Create_and_list_students_within_tenant()
    {
        var (db, tenantContext, hasher) = TestHelpers.CreateDb();
        var tenant = TestHelpers.CreateTenant();
        db.Tenants.Add(tenant);
        await db.SaveChangesAsync();
        tenantContext.Set(tenant.Id, Guid.NewGuid(), UserRole.Personal.ToString());

        var (students, _, _, _) = TestHelpers.CreateServices(db, tenantContext, hasher);
        var created = await students.CreateAsync(new CreateStudentRequest(
            "Maria Silva",
            "maria@test.com",
            "11988887777",
            new DateOnly(1995, 3, 10),
            "Emagrecimento",
            "Joelho sensível",
            "Mensal",
            250m,
            10));

        created.FullName.Should().Be("Maria Silva");
        created.MonthlyFee.Should().Be(250m);

        var list = await students.ListAsync("maria", true);
        list.Should().HaveCount(1);
        list[0].Id.Should().Be(created.Id);
    }

    [Fact]
    public async Task Deactivate_sets_student_inactive()
    {
        var (db, tenantContext, hasher) = TestHelpers.CreateDb();
        var tenant = TestHelpers.CreateTenant();
        var student = TestHelpers.CreateStudent(tenant);
        db.Tenants.Add(tenant);
        db.Students.Add(student);
        await db.SaveChangesAsync();
        tenantContext.Set(tenant.Id, Guid.NewGuid(), UserRole.Personal.ToString());

        var (students, _, _, _) = TestHelpers.CreateServices(db, tenantContext, hasher);
        var ok = await students.DeactivateAsync(student.Id);
        ok.Should().BeTrue();

        var updated = await students.GetByIdAsync(student.Id);
        updated!.IsActive.Should().BeFalse();
    }

    [Fact]
    public async Task Rejects_invalid_payment_due_day()
    {
        var (db, tenantContext, hasher) = TestHelpers.CreateDb();
        var tenant = TestHelpers.CreateTenant();
        db.Tenants.Add(tenant);
        await db.SaveChangesAsync();
        tenantContext.Set(tenant.Id, Guid.NewGuid(), UserRole.Personal.ToString());

        var (students, _, _, _) = TestHelpers.CreateServices(db, tenantContext, hasher);
        var act = () => students.CreateAsync(new CreateStudentRequest(
            "X", null, "11999999999", new DateOnly(1990, 1, 1), null, null, "Mensal", 100, 30));

        await act.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task Provision_login_creates_student_user()
    {
        var (db, tenantContext, hasher) = TestHelpers.CreateDb();
        var tenant = TestHelpers.CreateTenant();
        var student = TestHelpers.CreateStudent(tenant, "Portal Aluno");
        db.Tenants.Add(tenant);
        db.Students.Add(student);
        await db.SaveChangesAsync();
        tenantContext.Set(tenant.Id, Guid.NewGuid(), UserRole.Personal.ToString());

        var (students, _, _, _) = TestHelpers.CreateServices(db, tenantContext, hasher);
        var result = await students.ProvisionLoginAsync(student.Id, new ProvisionStudentLoginRequest("portal@test.com", "Aluno@123"));

        result.Email.Should().Be("portal@test.com");
        var dto = await students.GetByIdAsync(student.Id);
        dto!.HasPortalAccess.Should().BeTrue();
    }
}
