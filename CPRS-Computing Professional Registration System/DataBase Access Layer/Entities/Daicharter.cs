using System;
using System.Collections.Generic;

namespace CPRS_Data_Access_Layer.Models
{
    public partial class Daicharter
    {
        public Daicharter()
        {
            DegreeAwardingInstitute = new HashSet<DegreeAwardingInstitute>();
        }

        public int Id { get; set; }
        public DateTime? ApprovalDate { get; set; }
        public long RegionId { get; set; }
        public int CategoryId { get; set; }
        public bool IsDistanceLearning { get; set; }
        public short? Status { get; set; }

        public virtual DaicharterCategory Category { get; set; }
        public virtual Region Region { get; set; }
        public virtual ICollection<DegreeAwardingInstitute> DegreeAwardingInstitute { get; set; }
    }
}
