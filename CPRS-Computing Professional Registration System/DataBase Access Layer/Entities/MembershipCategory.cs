using System;
using System.Collections.Generic;

namespace CPRS_Data_Access_Layer.Models
{
    public partial class MembershipCategory
    {
        public MembershipCategory()
        {
            MembershipApplication = new HashSet<MembershipApplication>();
            MembershipFee = new HashSet<MembershipFee>();
            MembershipStatusLevel = new HashSet<MembershipStatusLevel>();
            RegisterNumberCount = new HashSet<RegisterNumberCount>();
        }

        public int Id { get; set; }
        public string Name { get; set; }
        public short Status { get; set; }
        public string Abbreviation { get; set; }

        public virtual ICollection<MembershipApplication> MembershipApplication { get; set; }
        public virtual ICollection<MembershipFee> MembershipFee { get; set; }
        public virtual ICollection<MembershipStatusLevel> MembershipStatusLevel { get; set; }
        public virtual ICollection<RegisterNumberCount> RegisterNumberCount { get; set; }
    }
}
