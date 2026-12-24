using CPRS_Computing_Professional_Registration_System.Interfaces;
using DTO.Basic_Information;
using Interfaces.Address;
using Interfaces.Basic_Information;
using Microsoft.AspNetCore.Mvc;

namespace CPRS_Computing_Professional_Registration_System.Controllers;

[ApiController]
[Route("api/computing-graduate")]
public sealed class ComputingGraduateController(
    ICurrentUser currentUser,
    IBasicInfoBL basicInfoBL,
    IAddressBL addressBL) : ControllerBase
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

    [HttpGet("mailing-information")]
    public async Task<IActionResult> GetMailingInformation(CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();

        var result = await basicInfoBL.GetMailingInfoAsync(userId, cancellationToken);
        return Ok(result);
    }

    [HttpGet("lookups/provinces")]
    public IActionResult GetMailingProvinces()
    {
        if (string.IsNullOrWhiteSpace(currentUser.UserId))
            return Unauthorized();

        return Ok(addressBL.GetAllRegionList(165));
    }

    [HttpGet("lookups/provinces/{provinceId:long}/districts")]
    public IActionResult GetMailingDistricts(long provinceId)
    {
        if (string.IsNullOrWhiteSpace(currentUser.UserId))
            return Unauthorized();
        if (provinceId <= 0)
            return BadRequest();

        return Ok(addressBL.GetAllRegionDistrictsList(provinceId));
    }

    [HttpGet("lookups/provinces/{provinceId:long}/cities")]
    public IActionResult GetMailingCities(long provinceId)
    {
        if (string.IsNullOrWhiteSpace(currentUser.UserId))
            return Unauthorized();
        if (provinceId <= 0)
            return BadRequest();

        return Ok(addressBL.GetAllRegionCitiesList(provinceId));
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

    [HttpGet("domicile-address")]
    public async Task<IActionResult> GetDomicileAddress(CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();

        var result = await basicInfoBL.GetDomicileAddressAsync(userId, cancellationToken);
        return Ok(result);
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