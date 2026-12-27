using Forja.Application.DTOs;
using Forja.Application.Services;
using Forja.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Forja.Api.Controllers;

[ApiController]
[Route("api/exercises")]
[Authorize]
public class ExercisesController : ControllerBase
{
    private readonly ExerciseService _exercises;

    public ExercisesController(ExerciseService exercises)
    {
        _exercises = exercises;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ExerciseDto>>> List(
        [FromQuery] string? muscleGroup,
        [FromQuery] BodySide? bodySide,
        [FromQuery] string? search,
        CancellationToken ct)
    {
        return Ok(await _exercises.ListAsync(muscleGroup, bodySide, search, ct));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ExerciseDto>> Get(Guid id, CancellationToken ct)
    {
        var item = await _exercises.GetAsync(id, ct);
        return item is null ? NotFound(new { message = "Exercício não encontrado." }) : Ok(item);
    }

    [HttpPost]
    [Authorize(Roles = "Personal")]
    public async Task<ActionResult<ExerciseDto>> Create([FromBody] UpsertExerciseRequest request, CancellationToken ct)
    {
        try
        {
            var created = await _exercises.CreateAsync(request, ct);
            return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Personal")]
    public async Task<ActionResult<ExerciseDto>> Update(Guid id, [FromBody] UpsertExerciseRequest request, CancellationToken ct)
    {
        try
        {
            var updated = await _exercises.UpdateAsync(id, request, ct);
            return updated is null ? NotFound(new { message = "Exercício não encontrado." }) : Ok(updated);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("{id:guid}/video")]
    [Authorize(Roles = "Personal")]
    public async Task<ActionResult<ExerciseDto>> UpdateVideo(
        Guid id,
        [FromBody] UpdateExerciseVideoRequest request,
        CancellationToken ct)
    {
        var updated = await _exercises.UpdateVideoAsync(id, request, ct);
        return updated is null ? NotFound(new { message = "Exercício não encontrado." }) : Ok(updated);
    }

    [HttpPost("{id:guid}/upload-video")]
    [Authorize(Roles = "Personal")]
    [RequestSizeLimit(100_000_000)]
    public async Task<ActionResult<ExerciseDto>> UploadVideo(Guid id, IFormFile file, CancellationToken ct)
    {
        if (file.Length == 0)
        {
            return BadRequest(new { message = "Arquivo vazio." });
        }

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (extension is not (".mp4" or ".webm" or ".mov"))
        {
            return BadRequest(new { message = "Envie um vídeo MP4, WEBM ou MOV." });
        }

        var mediaRoot = Path.Combine(Directory.GetCurrentDirectory(), "media", "exercises");
        Directory.CreateDirectory(mediaRoot);
        var fileName = $"{id:N}{extension}";
        var path = Path.Combine(mediaRoot, fileName);

        await using (var stream = System.IO.File.Create(path))
        {
            await file.CopyToAsync(stream, ct);
        }

        var updated = await _exercises.UpdateVideoAsync(
            id,
            new UpdateExerciseVideoRequest($"/media/exercises/{fileName}", VideoStatus.InReview, null),
            ct);

        return updated is null ? NotFound(new { message = "Exercício não encontrado." }) : Ok(updated);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "Personal")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var deleted = await _exercises.DeleteAsync(id, ct);
        return deleted ? NoContent() : NotFound(new { message = "Exercício não encontrado." });
    }
}
