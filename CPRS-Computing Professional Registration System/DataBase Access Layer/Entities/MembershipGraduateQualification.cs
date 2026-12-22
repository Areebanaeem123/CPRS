using System;
using System.Collections.Generic;

namespace CPRS_Data_Access_Layer.Models
{
    public partial class MembershipGraduateQualification
    {
        public int Id { get; set; }
        public int GraduateQualificationId { get; set; }
        public int MembershipApplicationId { get; set; }
        public short? Status { get; set; }

        public virtual GraduateQualification GraduateQualification { get; set; }
        public virtual MembershipApplication MembershipApplication { get; set; }
    }
}
