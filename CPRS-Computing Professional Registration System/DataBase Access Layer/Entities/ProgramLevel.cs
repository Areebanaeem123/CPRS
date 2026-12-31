using System;
using System.Collections.Generic;

namespace CPRS_Data_Access_Layer.Models
{
    public partial class ProgramLevel
    {
        public ProgramLevel()
        {
            ProgramCategory = new HashSet<ProgramCategory>();
        }

        public int Id { get; set; }
        public string Name { get; set; }
        public int StudyYears { get; set; }
        public short Status { get; set; }

        public virtual ICollection<ProgramCategory> ProgramCategory { get; set; }
    }
}
