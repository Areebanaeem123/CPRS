using DTO.DropDown;
using DTO.JsonModel;
using DTO.Membership;
using System;
using System.Collections.Generic;
using System.Text;

namespace Interfaces.Membership
{
    public interface IMembershipBL
    {
        List<DropDownList> AllMembershipCategory();
        short CheckUserMembership(string userId);

        bool ApplicationIsSubmitted(string userId);

        JsonReturnDTO SubmitCompGradApplication(string userId, int memTypeId, bool continueWithCg = false);
        GetCompGradInfoDTO GetCompGradApplicationData(string userId);
        ReviewApplicationDTO GetReviewApplication(string userId);
        CgOverviewTimelineDTO? GetCgOverviewTimeline(string userId);
        CgFeeChallanDTO? GetCgFeeChallan(string userId);
        List<DropDownList> GetCgPaidChallanBankOptions();
        JsonReturnDTO SubmitCgPaidChallan(string userId, int bankTypeId, DateTime? depositDate, int? depositAmount, byte[] paidChallan, string contentType, string? bankAddress);
        // Renewal
        JsonReturnDTO ApplyForRenewal(string userId, int memTypeId);
        ApplicationStatusDTO GetApplicationStatusForRenewalCG(string userId);
    }
}
