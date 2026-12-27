using Forja.Application.Abstractions;
using Forja.Application.DTOs;
using Forja.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Forja.Api.Controllers;

[ApiController]
[Route("api/workouts")]
[Authorize]
public class WorkoutsController : ControllerBase
{
    private readonly WorkoutService _workouts;
    private readonly ITenantContext _tenantContext;
    private readonly IApplicationDbContext _db;

    public WorkoutsController(WorkoutService workouts, ITenantContext tenantContext, IApplicationDbContext db)
    {
        _workouts = workouts;
        _tenantContext = tenantContext;
        _db = db;
    }

    [HttpGet("plans")]
    [Authorize(Roles = "Personal")]
    public async Task<ActionResult<IReadOnlyList<WorkoutPlanSummaryDto>>> ListPlans(
        [FromQuery] Guid? studentId,
        CancellationToken ct)
    {
        return Ok(await _workouts.ListPlansAsync(studentId, ct));
    }

    [HttpGet("plans/{id:guid}")]
    [Authorize(Roles = "Personal")]
    public async Task<ActionResult<WorkoutPlanDto>> GetPlan(Guid id, CancellationToken ct)
    {
        var plan = await _workouts.GetPlanAsync(id, ct);
        return plan is null ? NotFound(new { message = "Treino não encontrado." }) : Ok(plan);
    }

    [HttpPost("plans")]
    [Authorize(Roles = "Personal")]
    public async Task<ActionResult<WorkoutPlanDto>> CreatePlan([FromBody] UpsertWorkoutPlanRequest request, CancellationToken ct)
    {
        try
        {
            var created = await _workouts.CreatePlanAsync(request, ct);
            return CreatedAtAction(nameof(GetPlan), new { id = created.Id }, created);
        }
        catch (ArgumentException ex)
        {
            return MapArgument(ex);
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
        }
    }

    [HttpPut("plans/{id:guid}")]
    [Authorize(Roles = "Personal")]
    public async Task<ActionResult<WorkoutPlanDto>> UpdatePlan(
        Guid id,
        [FromBody] UpsertWorkoutPlanRequest request,
        CancellationToken ct)
    {
        try
        {
            var updated = await _workouts.UpdatePlanAsync(id, request, ct);
            return updated is null ? NotFound(new { message = "Treino não encontrado." }) : Ok(updated);
        }
        catch (ArgumentException ex)
        {
            return MapArgument(ex);
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
        }
    }

    [HttpDelete("plans/{id:guid}")]
    [Authorize(Roles = "Personal")]
    public async Task<IActionResult> DeletePlan(Guid id, CancellationToken ct)
    {
        var deleted = await _workouts.DeletePlanAsync(id, ct);
        return deleted ? NoContent() : NotFound(new { message = "Treino não encontrado." });
    }

    [HttpGet("me/active")]
    [Authorize(Roles = "Student")]
    public async Task<ActionResult<WorkoutPlanDto>> GetMyActivePlan(CancellationToken ct)
    {
        var studentId = await ResolveStudentIdAsync(ct);
        if (studentId is null)
        {
            return BadRequest(new { message = "Aluno não vinculado ao usuário." });
        }

        var plan = await _workouts.GetActivePlanForStudentAsync(studentId.Value, ct);
        return plan is null ? NotFound(new { message = "Nenhum treino ativo atribuído." }) : Ok(plan);
    }

    [HttpGet("me/history")]
    [Authorize(Roles = "Student")]
    public async Task<ActionResult<WorkoutHistoryResponse>> GetMyHistory(CancellationToken ct)
    {
        var studentId = await ResolveStudentIdAsync(ct);
        if (studentId is null)
        {
            return BadRequest(new { message = "Aluno não vinculado ao usuário." });
        }

        return Ok(await _workouts.GetHistoryAsync(studentId.Value, ct));
    }

    [HttpPost("me/sets")]
    [Authorize(Roles = "Student")]
    public async Task<ActionResult<WorkoutSetLogDto>> LogMySet([FromBody] LogSetRequest request, CancellationToken ct)
    {
        var studentId = await ResolveStudentIdAsync(ct);
        if (studentId is null)
        {
            return BadRequest(new { message = "Aluno não vinculado ao usuário." });
        }

        try
        {
            return Ok(await _workouts.LogSetAsync(studentId.Value, request, ct));
        }
        catch (ArgumentException ex)
        {
            return MapArgument(ex);
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
        }
    }

    [HttpGet("students/{studentId:guid}/active")]
    [Authorize(Roles = "Personal")]
    public async Task<ActionResult<WorkoutPlanDto>> GetStudentActivePlan(Guid studentId, CancellationToken ct)
    {
        try
        {
            var plan = await _workouts.GetActivePlanForStudentAsync(studentId, ct);
            return plan is null ? NotFound(new { message = "Nenhum treino ativo atribuído." }) : Ok(plan);
        }
        catch (ArgumentException ex)
        {
            return MapArgument(ex);
        }
    }

    [HttpGet("students/{studentId:guid}/history")]
    [Authorize(Roles = "Personal")]
    public async Task<ActionResult<WorkoutHistoryResponse>> GetStudentHistory(Guid studentId, CancellationToken ct)
    {
        try
        {
            return Ok(await _workouts.GetHistoryAsync(studentId, ct));
        }
        catch (ArgumentException ex)
        {
            return MapArgument(ex);
        }
    }

    private ActionResult MapArgument(ArgumentException ex)
    {
        if (ex.Message.Contains("não encontrado", StringComparison.OrdinalIgnoreCase))
        {
            return NotFound(new { message = ex.Message });
        }

        return BadRequest(new { message = ex.Message });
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
