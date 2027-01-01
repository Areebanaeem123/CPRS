using System.Linq;
using CPRS_Data_Access_Layer.Models;
using ReturnCodes;

namespace CPRS_Business_Logic.Applications.Common
{
    internal static class CgRejectedApplication
    {
        public static int? GetLatestRejectedApplicationId(CPRS_DatabaseContext db, string userId)
        {
            var applicationId = db.MembershipApplication
                .Where(application => application.Person.LoginId == userId
                    && application.MembershipCatId == (short)MembershipCategoryEnum.Computing_Graduate)
                .OrderByDescending(application => application.CreatedDate)
                .ThenByDescending(application => application.Id)
                .Select(application => (int?)application.Id)
                .FirstOrDefault();

            if (!applicationId.HasValue)
                return null;

            var latestVerificationStatus = db.MemChangeSet
                .Where(change => change.ApplicationId == applicationId.Value
                    && change.MemStatus.StatusNavigation.EnumId == (int)MemApplicationStatusEnum.Application_Verification
                    && change.IsLatest == true)
                .OrderByDescending(change => change.EntryDate)
                .ThenByDescending(change => change.Id)
                .Select(change => (short?)change.Status)
                .FirstOrDefault();

            return latestVerificationStatus == (short)StatusEnum.Rejected ? applicationId : null;
        }
    }
}
