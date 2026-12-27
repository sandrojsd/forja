using Forja.Application.Abstractions;
using Forja.Application.DTOs;
using Forja.Domain.Entities;
using Forja.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Forja.Application.Services;

public class StudentService
{
    private readonly IApplicationDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly IPasswordHasher _passwordHasher;

    public StudentService(
        IApplicationDbContext db,
        ITenantContext tenantContext,
        IPasswordHasher passwordHasher)
    {
        _db = db;
        _tenantContext = tenantContext;
        _passwordHasher = passwordHasher;
    }

    public async Task<IReadOnlyList<StudentDto>> ListAsync(string? search, bool? isActive, CancellationToken ct = default)
    {
        var query = _db.Students.AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(s => s.FullName.ToLower().Contains(term));
        }

        if (isActive.HasValue)
        {
            query = query.Where(s => s.IsActive == isActive.Value);
        }

        var students = await query
            .OrderBy(s => s.FullName)
            .ToListAsync(ct);

        var studentIds = students.Select(s => s.Id).ToList();
        var portalUsers = await _db.Users
            .Where(u => u.StudentId != null && studentIds.Contains(u.StudentId.Value))
            .Select(u => u.StudentId!.Value)
            .ToListAsync(ct);
        var portalSet = portalUsers.ToHashSet();

        return students.Select(s => StudentMapper.ToDto(s, portalSet.Contains(s.Id))).ToList();
    }

    public async Task<StudentDto?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var student = await _db.Students.FirstOrDefaultAsync(s => s.Id == id, ct);
        if (student is null)
        {
            return null;
        }

        var hasPortal = await _db.Users.AnyAsync(u => u.StudentId == id, ct);
        return StudentMapper.ToDto(student, hasPortal);
    }

    public async Task<StudentDto> CreateAsync(CreateStudentRequest request, CancellationToken ct = default)
    {
        Validate(request.PaymentDueDay, request.MonthlyFee);

        var student = new Student
        {
            TenantId = RequireTenantId(),
            FullName = request.FullName.Trim(),
            Email = NormalizeEmail(request.Email),
            WhatsApp = request.WhatsApp.Trim(),
            BirthDate = request.BirthDate,
            Goal = request.Goal?.Trim(),
            HealthNotes = request.HealthNotes?.Trim(),
            PlanName = string.IsNullOrWhiteSpace(request.PlanName) ? "Mensal" : request.PlanName.Trim(),
            MonthlyFee = request.MonthlyFee,
            PaymentDueDay = request.PaymentDueDay,
            IsActive = request.IsActive
        };

        _db.Students.Add(student);
        await _db.SaveChangesAsync(ct);
        return StudentMapper.ToDto(student, false);
    }

    public async Task<StudentDto?> UpdateAsync(Guid id, UpdateStudentRequest request, CancellationToken ct = default)
    {
        Validate(request.PaymentDueDay, request.MonthlyFee);

        var student = await _db.Students.FirstOrDefaultAsync(s => s.Id == id, ct);
        if (student is null)
        {
            return null;
        }

        student.FullName = request.FullName.Trim();
        student.Email = NormalizeEmail(request.Email);
        student.WhatsApp = request.WhatsApp.Trim();
        student.BirthDate = request.BirthDate;
        student.Goal = request.Goal?.Trim();
        student.HealthNotes = request.HealthNotes?.Trim();
        student.PlanName = string.IsNullOrWhiteSpace(request.PlanName) ? "Mensal" : request.PlanName.Trim();
        student.MonthlyFee = request.MonthlyFee;
        student.PaymentDueDay = request.PaymentDueDay;
        student.IsActive = request.IsActive;
        student.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);
        var hasPortal = await _db.Users.AnyAsync(u => u.StudentId == id, ct);
        return StudentMapper.ToDto(student, hasPortal);
    }

    public async Task<bool> DeactivateAsync(Guid id, CancellationToken ct = default)
    {
        var student = await _db.Students.FirstOrDefaultAsync(s => s.Id == id, ct);
        if (student is null)
        {
            return false;
        }

        student.IsActive = false;
        student.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<ProvisionStudentLoginResponse> ProvisionLoginAsync(
        Guid studentId,
        ProvisionStudentLoginRequest request,
        CancellationToken ct = default)
    {
        var student = await _db.Students.FirstOrDefaultAsync(s => s.Id == studentId, ct)
            ?? throw new KeyNotFoundException("Aluno não encontrado.");

        var email = NormalizeEmail(request.Email)
            ?? throw new InvalidOperationException("E-mail é obrigatório para o portal do aluno.");

        var existingOther = await _db.Users
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.Email == email && u.StudentId != studentId, ct);

        if (existingOther is not null)
        {
            throw new InvalidOperationException("Já existe um usuário com este e-mail.");
        }

        var user = await _db.Users.FirstOrDefaultAsync(u => u.StudentId == studentId, ct);
        if (user is null)
        {
            user = new User
            {
                TenantId = student.TenantId,
                StudentId = student.Id,
                FullName = student.FullName,
                Email = email,
                PasswordHash = _passwordHasher.Hash(request.Password),
                Role = UserRole.Student,
                IsActive = true
            };
            _db.Users.Add(user);
        }
        else
        {
            user.Email = email;
            user.PasswordHash = _passwordHasher.Hash(request.Password);
            user.FullName = student.FullName;
            user.IsActive = true;
            user.UpdatedAt = DateTime.UtcNow;
        }

        student.Email = email;
        student.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);

        return new ProvisionStudentLoginResponse(student.Id, email, "Credenciais do portal configuradas com sucesso.");
    }

    private Guid RequireTenantId() =>
        _tenantContext.TenantId ?? throw new InvalidOperationException("Tenant não resolvido.");

    private static string? NormalizeEmail(string? email) =>
        string.IsNullOrWhiteSpace(email) ? null : email.Trim().ToLowerInvariant();

    private static void Validate(int paymentDueDay, decimal monthlyFee)
    {
        if (paymentDueDay is < 1 or > 28)
        {
            throw new ArgumentException("O dia de vencimento deve estar entre 1 e 28.");
        }

        if (monthlyFee < 0)
        {
            throw new ArgumentException("A mensalidade não pode ser negativa.");
        }
    }
}
