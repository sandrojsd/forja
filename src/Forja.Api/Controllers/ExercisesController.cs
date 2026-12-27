using Forja.Application.Abstractions;
using Forja.Application.Common;
using Forja.Application.DTOs;
using Forja.Application.Services;
using Forja.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Forja.Api.Controllers;

[ApiController]
[Route("api/exercises")]
[Authorize]
public class ExercisesController : ControllerBase
{
    private const long MaxUploadBytes = 100_000_000;
    private readonly ExerciseService _exercises;
    private readonly IApplicationDbContext _db;
    private readonly IWebHostEnvironment _env;
    private readonly ITenantContext _tenantContext;

    public ExercisesController(
        ExerciseService exercises,
        IApplicationDbContext db,
        IWebHostEnvironment env,
        ITenantContext tenantContext)
    {
        _exercises = exercises;
        _db = db;
        _env = env;
        _tenantContext = tenantContext;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ExerciseDto>>> List(
        [FromQuery] string? muscleGroup,
        [FromQuery] BodySide? bodySide,
        [FromQuery] string? search,
        [FromQuery] VideoStatus? videoStatus,
        CancellationToken ct)
    {
        return Ok(await _exercises.ListAsync(muscleGroup, bodySide, search, videoStatus, ct));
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
        catch (InvalidOperationException ex)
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
    [RequestSizeLimit(MaxUploadBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxUploadBytes)]
    public async Task<ActionResult<ExerciseDto>> UploadVideo(Guid id, IFormFile file, CancellationToken ct)
    {
        if (file is null || file.Length == 0)
        {
            return BadRequest(new { message = "Arquivo vazio." });
        }

        if (file.Length > MaxUploadBytes)
        {
            return BadRequest(new { message = "Arquivo maior que 100 MB." });
        }

        var exercise = await _exercises.GetVisibleAsync(id, ct);
        if (exercise is null)
        {
            return NotFound(new { message = "Exercício não encontrado." });
        }

        var tenantId = _tenantContext.TenantId
            ?? throw new InvalidOperationException("Tenant não resolvido.");
        var tenant = await _db.Tenants.IgnoreQueryFilters().FirstOrDefaultAsync(t => t.Id == tenantId, ct);
        if (tenant is null)
        {
            return NotFound(new { message = "Tenant não encontrado." });
        }

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (extension is not (".mp4" or ".webm" or ".mov"))
        {
            return BadRequest(new { message = "Envie um vídeo MP4, WEBM ou MOV." });
        }

        await using var buffer = new MemoryStream();
        await file.CopyToAsync(buffer, ct);
        buffer.Position = 0;

        if (!LooksLikeVideo(buffer, extension, file.ContentType))
        {
            return BadRequest(new { message = "Assinatura do arquivo inválida. Envie um vídeo MP4/WEBM/MOV válido." });
        }

        buffer.Position = 0;
        var exerciseSlug = SlugHelper.ToSlug(exercise.Name);
        var relativeDir = Path.Combine("tenants", tenant.Slug, "exercises");
        var mediaRoot = Path.Combine(_env.ContentRootPath, "media", relativeDir);
        Directory.CreateDirectory(mediaRoot);

        var fileName = $"{exerciseSlug}{extension}";
        var path = Path.Combine(mediaRoot, fileName);

        await using (var stream = System.IO.File.Create(path))
        {
            await buffer.CopyToAsync(stream, ct);
        }

        var publicUrl = $"/media/{relativeDir.Replace('\\', '/')}/{fileName}";
        var updated = await _exercises.UpdateVideoAsync(
            id,
            new UpdateExerciseVideoRequest(publicUrl, VideoStatus.InReview, null),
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

    private static bool LooksLikeVideo(Stream stream, string extension, string? contentType)
    {
        if (!string.IsNullOrWhiteSpace(contentType)
            && !contentType.StartsWith("video/", StringComparison.OrdinalIgnoreCase)
            && !contentType.Equals("application/octet-stream", StringComparison.OrdinalIgnoreCase)
            && !contentType.Equals("application/mp4", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        Span<byte> header = stackalloc byte[12];
        var read = stream.Read(header);
        stream.Position = 0;
        if (read < 8)
        {
            return false;
        }

        return extension switch
        {
            ".mp4" or ".mov" => HasFtyp(header),
            ".webm" => header[0] == 0x1A && header[1] == 0x45 && header[2] == 0xDF && header[3] == 0xA3,
            _ => false
        };
    }

    private static bool HasFtyp(ReadOnlySpan<byte> header)
    {
        // ISO BMFF: bytes 4..7 = 'ftyp'
        return header.Length >= 8
               && header[4] == (byte)'f'
               && header[5] == (byte)'t'
               && header[6] == (byte)'y'
               && header[7] == (byte)'p';
    }
}
