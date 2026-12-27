using Forja.Application.Common;
using Forja.Application.DTOs;
using Forja.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Forja.Api.Controllers;

[ApiController]
[Route("api/tenant")]
[Authorize]
public class TenantController : ControllerBase
{
    // Folga para o envelope multipart; o arquivo em si continua limitado a 2 MB.
    private const long MaxLogoRequestBytes = ImageSignatureHelper.MaxLogoBytes + 64 * 1024;

    private readonly TenantSettingsService _settings;
    private readonly IWebHostEnvironment _env;

    public TenantController(TenantSettingsService settings, IWebHostEnvironment env)
    {
        _settings = settings;
        _env = env;
    }

    [HttpGet("settings")]
    [Authorize(Roles = "Personal")]
    public async Task<ActionResult<TenantSettingsDto>> GetSettings(CancellationToken ct)
    {
        try
        {
            return Ok(await _settings.GetSettingsAsync(ct));
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new { message = "Tenant não encontrado." });
        }
    }

    [HttpPut("settings")]
    [Authorize(Roles = "Personal")]
    public async Task<ActionResult<TenantSettingsDto>> UpdateSettings(
        [FromBody] UpdateTenantSettingsRequest request,
        CancellationToken ct)
    {
        try
        {
            return Ok(await _settings.UpdateSettingsAsync(request, ct));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new { message = "Tenant não encontrado." });
        }
    }

    [HttpGet("branding")]
    public async Task<ActionResult<TenantBrandingDto>> GetBranding(CancellationToken ct)
    {
        try
        {
            return Ok(await _settings.GetBrandingAsync(ct));
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new { message = "Tenant não encontrado." });
        }
    }

    [HttpPost("logo")]
    [Authorize(Roles = "Personal")]
    [RequestSizeLimit(MaxLogoRequestBytes)]
    // Mantém o upload inteiro em memória: nada vai para o disco antes da validação.
    [RequestFormLimits(
        MultipartBodyLengthLimit = MaxLogoRequestBytes,
        MemoryBufferThreshold = (int)MaxLogoRequestBytes)]
    public async Task<ActionResult<TenantSettingsDto>> UploadLogo(IFormFile? file, CancellationToken ct)
    {
        if (file is null || file.Length == 0)
        {
            return BadRequest(new { message = "Arquivo vazio." });
        }

        if (file.Length > ImageSignatureHelper.MaxLogoBytes)
        {
            return BadRequest(new { message = "Logo maior que 2 MB." });
        }

        await using var buffer = new MemoryStream((int)file.Length);
        await file.CopyToAsync(buffer, ct);

        try
        {
            var mediaRoot = Path.Combine(_env.ContentRootPath, "media");
            return Ok(await _settings.SaveLogoAsync(mediaRoot, buffer.ToArray(), file.ContentType, ct));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new { message = "Tenant não encontrado." });
        }
    }
}
