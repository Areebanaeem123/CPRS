using System;
using System.Collections.Generic;

namespace CPRS_Data_Access_Layer.Models
{
    public partial class ProgramCategory
    {
        public ProgramCategory()
        {
            GraduateQualification = new HashSet<GraduateQualification>();
            UndergraduateQualification = new HashSet<UndergraduateQualification>();
        }

        public int Id { get; set; }
        public string Name { get; set; }
        public int DepId { get; set; }
        public int ProgramLevelId { get; set; }
        public short? Status { get; set; }

        public virtual DepartmentCategory Dep { get; set; }
        public virtual ProgramLevel ProgramLevel { get; set; }
        public virtual ICollection<GraduateQualification> GraduateQualification { get; set; }
        public virtual ICollection<UndergraduateQualification> UndergraduateQualification { get; set; }
    }
}
