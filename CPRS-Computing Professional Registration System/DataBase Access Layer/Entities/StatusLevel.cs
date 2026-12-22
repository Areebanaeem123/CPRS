using System;
using System.Collections.Generic;

namespace CPRS_Data_Access_Layer.Models
{
    public partial class StatusLevel
    {
        public StatusLevel()
        {
            MembershipStatusLevel = new HashSet<MembershipStatusLevel>();
        }

        public int Id { get; set; }
        public string Name { get; set; }
        public short Status { get; set; }
        public int? EnumId { get; set; }

        public virtual ICollection<MembershipStatusLevel> MembershipStatusLevel { get; set; }
    }
}
