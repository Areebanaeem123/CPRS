using CPRS_Computing_Professional_Registration_System.Interfaces;
using DTO.Basic_Information;
using Interfaces.Basic_Information;
using Microsoft.AspNetCore.Mvc;

namespace CPRS_Computing_Professional_Registration_System.Controllers;

[ApiController]
[Route("api/computing-graduate")]
public sealed class ComputingGraduateController(
    ICurrentUser currentUser,
    IBasicInfoBL basicInfoBL) : ControllerBase
{
    [HttpGet("basic-information")]
    public async Task<IActionResult> GetBasicInformation(CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();

        var result = await basicInfoBL.GetBasicInfoAsync(userId, cancellationToken);
        return Ok(result);
    }

    [HttpPost("basic-information")]
    public async Task<IActionResult> SaveBasicInformation(
        [FromBody] BasicInfoDTO? request,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();
        if (request is null)
            return BadRequest();

        var result = await basicInfoBL.SaveBasicInfoAsync(userId, request, cancellationToken);
        return StatusCode(result.StatusCode, result.Response);
    }

    [HttpPost("mailing-information")]
    public async Task<IActionResult> SaveMailingInformation(
        [FromBody] MailingInfoDTO? request,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();
        if (request is null)
            return BadRequest();

        var result = await basicInfoBL.SaveMailingInfoAsync(userId, request, cancellationToken);
        return StatusCode(result.StatusCode, result.Response);
    }

    [HttpPost("domicile-address")]
    public async Task<IActionResult> SaveDomicileAddress(
        [FromBody] DomicileInfoDTO? request,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();
        if (request is null)
            return BadRequest();

        var result = await basicInfoBL.SaveDomicileInfoAsync(userId, request, cancellationToken);
        return StatusCode(result.StatusCode, result.Response);
    }
}