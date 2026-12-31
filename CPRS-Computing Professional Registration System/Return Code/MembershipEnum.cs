using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace ReturnCodes
{
    public enum MembershipCategoryEnum
    {
        [Display(Name = "Computing Graduate")]
        Computing_Graduate=1,

    }
    public enum MembershipEnum
    {
        Problem = 0,
        DonotExist = 1,
        ApplyingMembership = 2,
        RegisteredMembership = 3,
    }
    public enum MemApplicationStatusEnum
    {
        [Description("Account Activation")]
        Account_Activation=1,
        [Description("Email Verification")]
        Email_Verification=2,
        [Description("Application Submission")]
        Application_Submission=3,
        [Description("Application Verification")]
        Application_Verification=4,
        [Description("Fee Challan Submission")]
        FeeChallan_Submission=5,
        [Description("Fee Verification")]
        Fee_Verification=6,
        [Description("NCEAC No Allotment")]
        NCEAC_No_Allotment=7,
        [Description("Renewal Fee Challan Submission")]
        Renewal_Fee_Challan_Submission = 8,
        [Description("Renewal Fee Verification")]
        Renewal_Fee_Verification = 9,
        [Description("Renewed")]
        Renewed = 10,
    }

    // Added for renewal
    public enum MemRenewalStatusEnum
    {
        [Description("Renewal Fee Challan Submission")]
        Renewal_Fee_Challan_Submission = 8,
        [Description("Renewal Fee Verification")]
        Renewal_Fee_Verification = 9,
        [Description("Renewed")]
        Renewed = 10,
    }

    public enum MembershipTypeEnum
    {
        [Description("Life Time (5000/- PKR)")]
        Life_Time = 1,
        [Description("One Year (1000/- PKR)")]
        One_Year = 2,
        [Description("One Year (3050/- PKR)")]
        One_Year_Urgent = 4,
        [Description("One Year (7050/- PKR)")]
        Life_Time_Urgent = 5,

    }
}
