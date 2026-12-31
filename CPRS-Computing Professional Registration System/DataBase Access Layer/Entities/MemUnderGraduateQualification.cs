using System;
using System.Collections.Generic;

namespace CPRS_Data_Access_Layer.Models
{
    public partial class MemUnderGraduateQualification
    {
        public int Id { get; set; }
        public int UnderGraduateId { get; set; }
        public int MembershipId { get; set; }
        public short? Status { get; set; }

        public virtual MembershipApplication Membership { get; set; }
        public virtual UndergraduateQualification UnderGraduate { get; set; }
    }
}
