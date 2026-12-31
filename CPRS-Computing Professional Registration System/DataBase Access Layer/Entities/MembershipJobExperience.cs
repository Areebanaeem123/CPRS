using System;
using System.Collections.Generic;

namespace CPRS_Data_Access_Layer.Models
{
    public partial class MembershipJobExperience
    {
        public MembershipJobExperience()
        {
            MembershipApplication = new HashSet<MembershipApplication>();
        }

        public int Id { get; set; }
        public int JobExperienceId { get; set; }
        public int MembershipId { get; set; }
        public short? Status { get; set; }

        public virtual ICollection<MembershipApplication> MembershipApplication { get; set; }
    }
}
