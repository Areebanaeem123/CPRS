using System;
using System.Collections.Generic;
using System.Text;

namespace CPRS_Data_Access_Layer.Models
{
    public class UserClaim
    {
        public string Id { get; set; }
        public string UserId { get; set; }
        public string ClaimType { get; set; }
        public string ClaimValue { get; set; }
    }
}
