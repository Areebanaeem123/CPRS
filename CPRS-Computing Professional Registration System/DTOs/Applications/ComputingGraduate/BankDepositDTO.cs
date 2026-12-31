using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.Text;

namespace CPRS_Computing_Professional_Registration_System.DTOs.Applications.ComputingGraduate
{
    public class BankDepositDTO
    {
        public int BankTypeId { set; get; }
        public string BankAddress { set; get; }
        public DateTime? DepositDate { set; get; }
        public int? DepositAmount { set; get; }
        public byte[] FeeChallanImage { get; set; }

        public int BankDetailId { get; set; }
    }


    public class OnlineTransDTO
    {
        public int TransToBankId { set; get; }
        public int TransFromBankId { set; get; }
        public string BankDetail { get; set; }
        public string AccountNumber { set; get; }
        public string TransactionNumber { set; get; }
        public DateTime TransactionDate { set; get; }
        public int TransactionAmount { set; get; }

        public int TransBankDetailId { get; set; }
    }
    public class MembershipFeeChallanDTO
    {
        public string ChallanNo { get; set; }
        public string PrintedDate { get; set; }
        public string NCEACBankName { get; set; }
        public string NCEACBankBranch { get; set; }
        public string NCEACAccountNo { get; set; }
        public string ApplicationID { get; set; }
        public string ApplicantName { get; set; }
        public string CNICPassort { get; set; }
        public string MembershipType { get; set; }
        public string Duration { get; set; }
        public string AmountInNumber { get; set; }
        public string AmountInWords { get; set; }
    }
}
