using System;
using System.Collections.Generic;
using System.Text;

namespace CPRS_Data_Access_Layer.Models
{
    public class UserLogin
    {
        public string LoginProvider { get; set; }
        public string ProviderKey { get; set; }
        public string UserId { get; set; }
        public string ProviderDisplayName { get; set; }
    }
}
