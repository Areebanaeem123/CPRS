using System;
using System.Collections.Generic;

namespace CPRS_Data_Access_Layer.Models
{
    public partial class Qualification
    {
        public Qualification()
        {
            GraduateQualification = new HashSet<GraduateQualification>();
            UndergraduateQualification = new HashSet<UndergraduateQualification>();
        }

        public int Id { get; set; }
        public int PersonId { get; set; }
        public short Status { get; set; }

        public virtual Person Person { get; set; }
        public virtual ICollection<GraduateQualification> GraduateQualification { get; set; }
        public virtual ICollection<UndergraduateQualification> UndergraduateQualification { get; set; }
    }
}
