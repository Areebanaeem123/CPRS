using System;
using System.Collections.Generic;
using System.Text;

namespace DTO.Basic_Information
{
    public class BasicInfoDTO
    {
        public string? ApplicantName { get; set; }
        public string? FatherName { get; set; }
        public string? MotherName { get; set; }
        public string? CNIC { get; set; }
        public DateTime DOB { get; set; }
        public string? Email { get; set; }
        public string? NationalityID { get; set; }
        public string? PhoneNumber { get; set; }
        public string? PassportNumber { get; set; }
        public bool? IsPakistani { get; set; }
        public int ReligionID { get; set; }
        public int GenderID { get; set; }
    }

    public class BasicInfoReadDTO
    {
        public string? ApplicantName { get; set; }
        public string? FatherName { get; set; }
        public string? MotherName { get; set; }
        public string? CNIC { get; set; }
        public string? PassportNumber { get; set; }
        public DateTime? DOB { get; set; }
        public string? Email { get; set; }
        public string? NationalityID { get; set; }
        public string? PhoneNumber { get; set; }
        public bool? IsPakistani { get; set; }
        public int? ReligionID { get; set; }
        public int? GenderID { get; set; }
        public bool ApplicantNameLocked { get; set; }
        public bool CNICLocked { get; set; }
        public bool PassportNumberLocked { get; set; }
        public bool EmailLocked { get; set; }
        public bool ApplicantTypeLocked { get; set; }
    }
}
