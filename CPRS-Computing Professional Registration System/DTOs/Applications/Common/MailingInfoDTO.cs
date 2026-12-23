using System;
using System.Collections.Generic;
using System.Text;

namespace DTO.Basic_Information
{
    public class MailingInfoDTO
    {
        public string Address { get; set; }
        public int CityID { get; set; }
        public int DistrictID { get; set; }
        public int ProvinceID { get; set; }
        public int CountryID { get; set; }
        public bool IsPakistani { get; set; }
    }

    public class MailingInfoReadDTO
    {
        public string? Address { get; set; }
        public int CityID { get; set; }
        public int DistrictID { get; set; }
        public int ProvinceID { get; set; }
        public int CountryID { get; set; }
        public bool IsLocked { get; set; }
    }
}
