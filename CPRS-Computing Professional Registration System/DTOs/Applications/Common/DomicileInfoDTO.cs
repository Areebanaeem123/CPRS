using System;
using System.Collections.Generic;
using System.Text;

namespace DTO.Basic_Information
{
    public class DomicileInfoDTO
    {
        public string PermanentAddress { get; set; }
        public int CityID { get; set; }
        public int DistrictID { get; set; }
        public int DomicileProvinceID { get; set; }
        public int CountryID { get; set; }
        public bool IsPakistani { get; set; }
    }

    public class DomicileInfoReadDTO
    {
        public string? PermanentAddress { get; set; }
        public int CityID { get; set; }
        public int DistrictID { get; set; }
        public int DomicileProvinceID { get; set; }
        public int CountryID { get; set; }
        public bool IsLocked { get; set; }
    }
}