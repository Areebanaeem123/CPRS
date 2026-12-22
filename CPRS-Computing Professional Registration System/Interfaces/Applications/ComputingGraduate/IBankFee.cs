using CPRS_Computing_Professional_Registration_System.DTOs.Applications.ComputingGraduate;
using DTO.DropDown;
using DTO.JsonModel;
using System;
using System.Collections.Generic;
using System.Text;

namespace Interfaces.Bank
{
    public interface IBankFee
    {
        JsonReturnDTO SubmitBankDeposit(string UserId, BankDepositDTO model);
        // for renew
        JsonReturnDTO SubmitRenewBankDeposit(string UserId, BankDepositDTO model);
        BankDepositDTO GetBankDepositData(string UserId);
        JsonReturnDTO SubmitOnlineTransaction(string UserId, OnlineTransDTO model);
        MembershipFeeChallanDTO GetFeeChallanData(string UserId, int bankId);
        MembershipFeeChallanDTO GetUrgentFeeChallanData(string UserId, int bankId);
        List<DropDownList> BankList();
    }
}
