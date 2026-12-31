using System;
using System.Collections.Generic;
using System.Text;

namespace DTO.SearchPersonal
{
  public class SearchPersonalInfoDTO
    {
        public string PersonalName { get; set; }
        public string PersonalInstitute { get; set; }
        public string PersonalRegNumber { get; set; }
        public string PersonalDegree { get; set; }
        public string MembershipValidity { get; set; }
        public string Title { get; set; }
        public string MemDuration { get; set; }
        public string MemStatus { get; set; }
        //public string profilePicture { get; set; }
    }
}
