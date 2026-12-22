using System;
using System.Collections.Generic;
using System.Text;

namespace CPRS_Computing_Professional_Registration_System.DTOs.Applications.ComputingGraduate
{
    public class AASStudentVerificationResponseDTO
    {
        public int Code { get; set; }
        public string Message { get; set; }
        public bool IsAccreditedBatch { get; set; }
        public int RegStdId { get; set; }
        public bool IsSubmitted { get; set; }
        public bool IsMarkedGraduated { get; set; }
        public bool IsBMarkedGraduated { get; set; }
        public bool IsDataAvailable { get; set; }
    }
}
