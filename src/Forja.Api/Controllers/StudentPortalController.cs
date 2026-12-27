using Forja.Application.Abstractions;
using Forja.Application.DTOs;
using Forja.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Forja.Api.Controllers;

[ApiController]
[Route("api/student")]
[Authorize(Roles = "Student")]
public class StudentPortalController : ControllerBase
{
    private readonly WorkoutService _workouts;
    private readonly ITenantContext _tenantContext;
    private readonly IApplicationDbContext _db;

    public StudentPortalController(WorkoutService workouts, ITenantContext tenantContext, IApplicationDbContext db)
    {
        _workouts = workouts;
        _tenantContext = tenantContext;
        _db = db;
    }

    [HttpGet("exercises/{exerciseId:guid}/progress")]
    public async Task<ActionResult<ExerciseProgressDetailDto>> GetExerciseProgress(
        Guid exerciseId,
        CancellationToken ct)
    {
        var studentId = await ResolveStudentIdAsync(ct);
        if (studentId is null)
        {
            return BadRequest(new { message = "Aluno não vinculado ao usuário." });
        }

        try
        {
            var progress = await _workouts.GetExerciseProgressAsync(studentId.Value, exerciseId, ct);
            return progress is null
                ? NotFound(new { message = "Exercício não encontrado." })
                : Ok(progress);
        }
        catch (ArgumentException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    private async Task<Guid?> ResolveStudentIdAsync(CancellationToken ct)
    {
        if (_tenantContext.UserId is null)
        {
            return null;
        }

        var user = await _db.Users.IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.Id == _tenantContext.UserId && u.TenantId == _tenantContext.TenantId, ct);
        return user?.StudentId;
    }
}
