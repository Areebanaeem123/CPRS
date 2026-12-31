using System;
using System.Collections.Generic;
using System.Text;

namespace DTO.Membership
{
    public class GetUserInfoDTO
    {
        public string userName { get; set; }
        public string emailAddress { get; set; }
        public string phoneNumber { get; set; }
        public string profilePicture { get; set; }
    }
}
