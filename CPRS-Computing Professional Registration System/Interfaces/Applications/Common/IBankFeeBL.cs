using System;
using System.Collections.Generic;
using DTO.DropDown;
using DTO.Membership;
using DTO.JsonModel;

namespace Interfaces.Applications.Common
{
    public interface IBankFeeBL
    {
        CgFeeChallanDTO? GetCgFeeChallan(string userId);
        List<DropDownList> GetCgPaidChallanBankOptions();
        JsonReturnDTO SubmitCgPaidChallan(string userId, int bankTypeId, DateTime? depositDate, int? depositAmount, byte[] paidChallan, string contentType, string? bankAddress);
    }
}
