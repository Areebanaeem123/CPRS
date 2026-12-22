using System;
using System.Collections.Generic;
using System.Text;

namespace DTO.Qualification
{
    public class AddGraduationInfoDTO
    {
        public int InstituteID { get; set; }
        public int ProgramCategoryID { get; set; }
        public int IntakeBatchYear { get; set; }
        public int IntakeBatchSession { get; set; }
        public DateTime CompletionDate { get; set; }
        public Nullable<int> DegreeAwardingInstituteID { get; set; }
        public bool IsAffiliated { get; set; }
    }
}
