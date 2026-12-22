using CPRS_Computing_Professional_Registration_System.DTOs.Applications.ComputingGraduate;
using DTO.Membership;
using System;
using System.Collections.Generic;
using System.Text;

namespace DTO.UserStatistics
{
   public class UserStatisticsDTO
    {
        public string userName { get; set; }
        public string emailAddress { get; set; }
        public string phoneNumber { get; set; }
        public string profilePicture { get; set; }

        public short AppCurrentStatusEnumID { get; set; }

        public string registrationNo { get; set; }
        public string registrationDate { set; get; }
        public string cardAllotDate { get; set; }
        public string cardExpireDate { get; set; }
        public string cardNumber { get; set; }
        public string ApplicationSubmitted { set; get; }
        public string AppCreated { set; get; }
        public string MembershipExpiry { set; get; }
        public bool RenewAllow { set; get; }
        public bool RenewalApproved { set; get; }

        public ApplicationStatusDTO applicationStatus = new ApplicationStatusDTO();
        public BankDepositDTO bankdepositinfo { set; get; }
        public OnlineTransDTO onlinetransactionInfo { get; set; }
    }
}
