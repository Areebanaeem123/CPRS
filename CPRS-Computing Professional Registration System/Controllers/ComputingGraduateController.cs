using CPRS_Computing_Professional_Registration_System.Interfaces;
using CPRS_Computing_Professional_Registration_System.Interfaces.Applications.ComputingGraduate;
using Interfaces.Applications.Common;
using CPRS_Computing_Professional_Registration_System.DTOs.Applications.ComputingGraduate;
using DTO.Membership;
using DTO.Basic_Information;
using DTO.DocumentUpload;
using DTO.Qualification;
using Interfaces.Address;
    using Interfaces.Basic_Information;
    using Interfaces.Institute;
    using Interfaces.Program;
    using Interfaces.Membership;
    using Microsoft.AspNetCore.Mvc;
    using ReturnCodes;
    using CPRS_Business_Logic.ApiInfrastructure.Client;
using Microsoft.AspNetCore.Http;
using System.IO;

namespace CPRS_Computing_Professional_Registration_System.Controllers;

[ApiController]
[Route("api/computing-graduate")]
public sealed class ComputingGraduateController(
    ICurrentUser currentUser,
    IBasicInfoBL basicInfoBL,
    IAddressBL addressBL,
    IInstituteBL instituteBL,
    IProgramBL programBL,
    IQualificationBL qualificationBL,
    IMembershipBL membershipBL,
    IBankFeeBL bankFeeBL,
    ILogger<ComputingGraduateController> logger) : ControllerBase
{
    [HttpGet("lookups/aas")]
    public IActionResult GetAasLookups()
    {
        if (string.IsNullOrWhiteSpace(currentUser.UserId))
            return Unauthorized();

        return Ok(new
        {
            institutes = instituteBL.GetAllInstitute(),
            programCategories = programBL.GetAllProgramCaegory(),
            batchYears = programBL.GetFullYearsList(),
            sessions = new[]
            {
                new { id = (int)SessionEnum.Spring, name = nameof(SessionEnum.Spring) },
                new { id = (int)SessionEnum.Fall, name = nameof(SessionEnum.Fall) }
            }
        });
    }

    [HttpGet("application-exists")]
    public async Task<IActionResult> HasExistingCgApplication(CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();

        var exists = await qualificationBL.HasExistingCgApplicationAsync(userId, cancellationToken);
        return Ok(new { exists });
    }

    [HttpGet("application-card-state")]
    public async Task<IActionResult> GetCgApplicationCardState(CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();

        var state = await qualificationBL.GetCgApplicationCardStateAsync(userId, cancellationToken);
        return Ok(new { state });
    }

    [HttpPost("apply")]
    public async Task<IActionResult> ApplyForCG(
        [FromBody] AddGraduationInfoDTO? request,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();
        if (request is null)
            return BadRequest(new { message = "Application details are required." });

        try
        {
            var result = await qualificationBL.ApplyForCG(userId, request, cancellationToken);
            if (!result.IsError)
                return Ok(result);
            if (result.message == "Membership already Exist")
                return Conflict(new { message = result.message });
            return BadRequest(new { message = result.message });
        }
        catch (AasVerificationException)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { message = "AAS is not responding. Please try again." });
        }
    }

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

    [HttpGet("lookups/education")]
    public IActionResult GetEducationLookups()
    {
        if (string.IsNullOrWhiteSpace(currentUser.UserId))
            return Unauthorized();

        return Ok(new
        {
            boards = programBL.GetAllBoardList(),
            matricProgramCategories = programBL.GetAllMatricList(),
            intermediateProgramCategories = programBL.GetAllIntermediateList()
        });
    }

    [HttpGet("lookups/degree-awarding-institutes")]
    public IActionResult GetDegreeAwardingInstitutes()
    {
        if (string.IsNullOrWhiteSpace(currentUser.UserId))
            return Unauthorized();

        return Ok(instituteBL.GetAllDegreeAwardingInstitute());
    }

    [HttpGet("graduate-information")]
    public IActionResult GetGraduateInformation()
    {
        var userId = currentUser.UserId;
        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();

        var result = qualificationBL.GetGraduateInfo(userId);
        return result.InstituteID > 0
            ? Ok(result)
            : NotFound(new { message = "Your saved graduate application could not be found." });
    }

    [HttpPost("graduate-information")]
    public IActionResult SaveGraduateInformation([FromBody] SaveGraduationInfoDTO? request)
    {
        var userId = currentUser.UserId;
        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();
        if (request is null)
            return BadRequest(new { message = "Graduate information is required." });

        var result = qualificationBL.SaveGraduateInfo(userId, request);
        return result.icon == JsonIconEnum.error.ToString()
            ? BadRequest(new { message = result.message })
            : Ok(result);
    }

    [HttpGet("application-progress")]
    public IActionResult GetApplicationProgress()
    {
        var userId = currentUser.UserId;
        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();

        return Ok(qualificationBL.GetCgApplicationProgress(userId));
    }

    [HttpGet("lookups/companies")]
    public IActionResult GetEmploymentCompanies()
    {
        if (string.IsNullOrWhiteSpace(currentUser.UserId))
            return Unauthorized();

        return Ok(programBL.GetCompanyName().Where(company => company.Id != 1000));
    }

    [HttpGet("employment-information")]
    public IActionResult GetEmploymentInformation()
    {
        var userId = currentUser.UserId;
        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();

        return Ok(qualificationBL.GetCgEmploymentInformation(userId));
    }

    [HttpPost("employment-information")]
    public IActionResult SaveEmploymentInformation([FromBody] EmploymentDTO? request)
    {
        var userId = currentUser.UserId;
        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();
        if (request is null)
            return BadRequest(new { message = "Employment information is required." });

        var result = qualificationBL.SaveEmploymentInfo(userId, request);
        return result.icon == JsonIconEnum.error.ToString()
            ? BadRequest(new { message = result.message })
            : Ok(result);
    }

    [HttpGet("matric-information")]
    public IActionResult GetMatricInformation()
    {
        var userId = currentUser.UserId;
        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();

        return Ok(qualificationBL.GetMatricInfo(userId));
    }

    [HttpPost("matric-information")]
    public IActionResult SaveMatricInformation([FromBody] SaveMatricInfoDTO? request)
    {
        var userId = currentUser.UserId;
        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();
        if (request is null)
            return BadRequest(new { message = "Matric information is required." });

        var result = qualificationBL.SaveMatricInfo(userId, request);
        return result.icon == JsonIconEnum.error.ToString()
            ? BadRequest(new { message = result.message })
            : Ok(result);
    }

    [HttpGet("intermediate-information")]
    public IActionResult GetIntermediateInformation()
    {
        var userId = currentUser.UserId;
        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();

        return Ok(qualificationBL.GetInterInfo(userId));
    }

    [HttpPost("intermediate-information")]
    public IActionResult SaveIntermediateInformation([FromBody] SaveInterInfoDTO? request)
    {
        var userId = currentUser.UserId;
        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();
        if (request is null)
            return BadRequest(new { message = "Intermediate information is required." });

        var result = qualificationBL.SaveInterInfor(userId, request);
        return result.icon == JsonIconEnum.error.ToString()
            ? BadRequest(new { message = result.message })
            : Ok(result);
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

    [HttpGet("identity-documents")]
    public IActionResult GetIdentityDocuments()
    {
        var userId = currentUser.UserId;
        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();

        return Ok(basicInfoBL.GetUploadDocument(userId));
    }

    [HttpPost("identity-documents")]
    public IActionResult SaveIdentityDocuments([FromBody] DocumentUploadDTO? request)
    {
        var userId = currentUser.UserId;
        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();
        if (request is null)
            return BadRequest(new { message = "Select the photo and both CNIC images." });

        var result = basicInfoBL.SaveUploadDocument(userId, request);
        return result.icon == JsonIconEnum.error.ToString()
            ? BadRequest(new { message = result.message })
            : Ok(result);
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

    [HttpGet("application-timeline")]
    public IActionResult GetApplicationTimeline()
    {
        var userId = currentUser.UserId;
        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();

        try
        {
            return Ok(membershipBL.GetCgOverviewTimeline(userId));
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Unable to load the CG application timeline for the current user.");
            return BadRequest(new { message = "Unable to load application timeline." });
        }
    }

    [HttpGet("fee-challan")]
    public IActionResult GetCgFeeChallan()
    {
        var userId = currentUser.UserId;
        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();

        try
        {
            var challan = bankFeeBL.GetCgFeeChallan(userId);
            return challan == null
                ? NotFound(new { message = "No accepted Computing Graduate challan is available for this account." })
                : Ok(challan);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Unable to load the CG fee challan for the current user.");
            return BadRequest(new { message = "Unable to load the fee challan." });
        }
    }

    [HttpGet("fee-challan/banks")]
    public IActionResult GetCgPaidChallanBankOptions()
    {
        if (string.IsNullOrWhiteSpace(currentUser.UserId))
            return Unauthorized();

        try
        {
            return Ok(bankFeeBL.GetCgPaidChallanBankOptions());
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Unable to load CG paid-challan bank options for the current user.");
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = "Unable to load bank options." });
        }
    }

    [HttpPost("fee-challan/paid-copy")]
    [RequestSizeLimit(600 * 1024)]
    public async Task<IActionResult> SubmitCgPaidChallan(
        [FromForm] IFormFile? paidChallan,
        [FromForm] int? bankTypeId,
        [FromForm] DateTime? depositDate,
        [FromForm] int? depositAmount,
        [FromForm] string? bankAddress,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();
        if (paidChallan is null || paidChallan.Length == 0)
            return BadRequest(new { message = "A paid challan image is required." });
        if (paidChallan.Length > 500 * 1024)
            return BadRequest(new { message = "The paid challan image must be 500 KB or smaller." });
        if (!bankTypeId.HasValue || bankTypeId.Value <= 0 || !depositDate.HasValue || !depositAmount.HasValue || depositAmount.Value <= 0)
            return BadRequest(new { message = "Select a bank, enter the deposit date, and enter an amount greater than zero." });

        try
        {
            await using var buffer = new MemoryStream();
            await paidChallan.CopyToAsync(buffer, cancellationToken);
            var result = bankFeeBL.SubmitCgPaidChallan(userId, bankTypeId.Value, depositDate, depositAmount, buffer.ToArray(), paidChallan.ContentType, bankAddress);
            return result.icon == JsonIconEnum.error.ToString() ? BadRequest(result) : Ok(result);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Unable to submit the CG paid challan for the current user.");
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = "Unable to submit the paid challan. Please try again." });
        }
    }

    [HttpGet("review-application")]
    public IActionResult GetReviewApplication()
    {
        var userId = currentUser.UserId;
        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();

        try
        {
            var result = membershipBL.GetReviewApplication(userId);
            return Ok(result);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Unable to load review data for the current user.");
            return BadRequest(new { message = "Unable to load review data." });
        }
    }

    [HttpPost("submit-application")]
    public IActionResult SubmitApplication([FromBody] SubmitApplicationDTO? request)
    {
        var userId = currentUser.UserId;
        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();
        if (request is null || request.MembershipTypeId <= 0)
            return BadRequest(new { message = "Membership type is required." });

        var result = membershipBL.SubmitCompGradApplication(userId, request.MembershipTypeId, request.ContinueWithCg);
        return result.icon == JsonIconEnum.error.ToString()
            ? BadRequest(result)
            : Ok(result);
    }
}