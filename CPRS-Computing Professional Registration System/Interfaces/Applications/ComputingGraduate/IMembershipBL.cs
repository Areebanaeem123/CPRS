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

        JsonReturnDTO SubmitCompGradApplication(string userId, int memTypeId);
        GetCompGradInfoDTO GetCompGradApplicationData(string userId);
        ReviewApplicationDTO GetReviewApplication(string userId);
        // Renewal
        JsonReturnDTO ApplyForRenewal(string userId, int memTypeId);
        ApplicationStatusDTO GetApplicationStatusForRenewalCG(string userId);
    }
}
