using Forja.Application.DTOs;
using Forja.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Forja.Api.Controllers;

[ApiController]
[Route("api/students")]
[Authorize(Roles = "Personal")]
public class StudentsController : ControllerBase
{
    private readonly StudentService _studentService;
    private readonly WorkoutService _workouts;

    public StudentsController(StudentService studentService, WorkoutService workouts)
    {
        _studentService = studentService;
        _workouts = workouts;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<StudentDto>>> List(
        [FromQuery] string? search,
        [FromQuery] bool? isActive,
        CancellationToken ct)
    {
        var result = await _studentService.ListAsync(search, isActive, ct);
        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<StudentDto>> Get(Guid id, CancellationToken ct)
    {
        var result = await _studentService.GetByIdAsync(id, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpPost]
    public async Task<ActionResult<StudentDto>> Create([FromBody] CreateStudentRequest request, CancellationToken ct)
    {
        try
        {
            var result = await _studentService.CreateAsync(request, ct);
            return CreatedAtAction(nameof(Get), new { id = result.Id }, result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<StudentDto>> Update(Guid id, [FromBody] UpdateStudentRequest request, CancellationToken ct)
    {
        try
        {
            var result = await _studentService.UpdateAsync(id, request, ct);
            return result is null ? NotFound() : Ok(result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("{id:guid}/deactivate")]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken ct)
    {
        var ok = await _studentService.DeactivateAsync(id, ct);
        return ok ? NoContent() : NotFound();
    }

    [HttpPost("{id:guid}/portal-login")]
    public async Task<ActionResult<ProvisionStudentLoginResponse>> ProvisionLogin(
        Guid id,
        [FromBody] ProvisionStudentLoginRequest request,
        CancellationToken ct)
    {
        try
        {
            var result = await _studentService.ProvisionLoginAsync(id, request, ct);
            return Ok(result);
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpGet("{studentId:guid}/progress")]
    public async Task<ActionResult<StudentProgressSummaryDto>> GetProgress(Guid studentId, CancellationToken ct)
    {
        try
        {
            return Ok(await _workouts.GetStudentProgressSummaryAsync(studentId, ct));
        }
        catch (ArgumentException ex)
        {
            // Query filters hide cross-tenant students → treat as not found.
            return NotFound(new { message = ex.Message });
        }
    }
}
