using System;
using System.Collections.Generic;

namespace CPRS_Data_Access_Layer.Models
{
    public partial class MembershipStatusLevel
    {
        public MembershipStatusLevel()
        {
            MemChangeSet = new HashSet<MemChangeSet>();
        }

        public int Id { get; set; }
        public int StatusId { get; set; }
        public int? MembershipCatId { get; set; }
        public short? Status { get; set; }

        public virtual MembershipCategory MembershipCat { get; set; }
        public virtual StatusLevel StatusNavigation { get; set; }
        public virtual ICollection<MemChangeSet> MemChangeSet { get; set; }
    }
}
