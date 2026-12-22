using System;
using System.Collections.Generic;
using System.Text;

namespace DTO.Qualification
{
    public class SaveGraduationInfoDTO
    {
        public int InstituteID { get; set; }
        public int ProgramCatID { get; set; }
        public int IntakeBatchYearID { get; set; }
        public int IntakeBatchSessionID { get; set; }
        public int PassingYearID { get; set; }
        public float ObtainedCGPA { get; set; }
        public float TotalCGPA { get; set; }
        public bool IsAttested { get; set; }
        public string TicketNumber { get; set; }
    }
}
