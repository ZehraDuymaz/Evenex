using Evenex.Application.OrganizerApplications;
using Evenex.Common.Hashing;
using Evenex.Domain.Common;
using Evenex.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Evenex.Api.Controllers;

/// <summary>
/// Organizatör başvuruları: api/organizerapplication
///   Giriş yapmış herkes:  başvur (POST), kendi başvurusunu gör (GET mine)
///   Sadece Admin:         tüm başvuruları listele, onayla, reddet
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize] // Sınıfa konunca tüm endpoint'ler için geçerli: token olmadan hiçbirine girilemez
public class OrganizerApplicationController : ControllerBase
{
    private readonly OrganizerApplicationService _applicationService;

    public OrganizerApplicationController(OrganizerApplicationService applicationService)
    {
        _applicationService = applicationService;
    }

    [HttpPost]
    public async Task<IActionResult> Apply([FromBody] CreateOrganizerApplicationDto dto)
    {
        var created = await _applicationService.ApplyAsync(dto);
        return Created($"/api/organizerapplication/{created.HashedId}", created);
    }

    // GET api/organizerapplication/mine -> kullanıcının son başvurusu.
    // Hiç başvurmadıysa servis null döner; Ok(null) ASP.NET'te otomatik olarak 204 No Content olur.
    [HttpGet("mine")]
    public async Task<IActionResult> GetMine() => Ok(await _applicationService.GetMineAsync());

    // GET api/organizerapplication?status=Pending -> durum filtresi isteğe bağlı (yazılmazsa hepsi)
    [Authorize(Roles = RoleNames.Admin)]
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] ApplicationStatus? status)
        => Ok(await _applicationService.GetAllAsync(status));

    [Authorize(Roles = RoleNames.Admin)]
    [HttpPost("{id}/approve")]
    public async Task<IActionResult> Approve([HashId] int id) => Ok(await _applicationService.ApproveAsync(id));

    [Authorize(Roles = RoleNames.Admin)]
    [HttpPost("{id}/reject")]
    public async Task<IActionResult> Reject([HashId] int id, [FromBody] RejectOrganizerApplicationDto dto)
        => Ok(await _applicationService.RejectAsync(id, dto));
}
