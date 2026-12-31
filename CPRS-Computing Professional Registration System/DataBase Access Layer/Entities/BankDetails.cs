using System;
using System.Collections.Generic;

namespace CPRS_Data_Access_Layer.Models
{
    public partial class BankDetails
    {
        public BankDetails()
        {
            BankDetailChallan = new HashSet<BankDetailChallan>();
        }

        public int Id { get; set; }
        public int? ApplicationId { get; set; }
        public int BankTypeId { get; set; }
        public int? PaymentTypeId { get; set; }
        public string? DepositSlipNumber { get; set; }
        public DateTime? DepositDate { get; set; }
        public int? DepositAmount { get; set; }
        public string? BankDetails1 { get; set; }
        public short Status { get; set; }
        public string? AccountNumber { get; set; }
        public string? TransactionNumber { get; set; }
        public int? TransferFrom { get; set; }
        public int? RenewalId { get; set; }
        public int? TotalAmount { get; set; }
        public string? TotalAmountInEnglish { get; set; }
        public DateTime? EntryDate { get; set; }

        public virtual MembershipApplication Application { get; set; }
        public virtual BankType BankType { get; set; }
        public virtual PaymentMethods PaymentType { get; set; }
        public virtual Renewal Renewal { get; set; }
        public virtual BankType TransferFromNavigation { get; set; }
        public virtual ICollection<BankDetailChallan> BankDetailChallan { get; set; }
    }
}
