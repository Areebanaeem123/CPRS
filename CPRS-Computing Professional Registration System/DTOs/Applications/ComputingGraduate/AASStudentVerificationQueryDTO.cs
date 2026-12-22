using System;
using System.Collections.Generic;
using System.Text;

namespace CPRS_Computing_Professional_Registration_System.DTOs.Applications.ComputingGraduate
{
    public class AASStudentVerificationQueryDTO
    {
        public bool IsWithCNIC { get; set; }
        public string CNIC { get; set; }
        public string Passport { get; set; }
        public int ProgramCategoryID { get; set; }
        public int InstID { get; set; }
        public int BYear { get; set; }//batch Year
        public int BSession { get; set; }//batch Session
    }
}
