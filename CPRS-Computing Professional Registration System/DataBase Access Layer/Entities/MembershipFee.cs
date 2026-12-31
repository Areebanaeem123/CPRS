using System;
using System.Collections.Generic;

namespace CPRS_Data_Access_Layer.Models
{
    public partial class MembershipFee
    {
        public MembershipFee()
        {
            Renewal = new HashSet<Renewal>();
        }

        public int Id { get; set; }
        public int Fee { get; set; }
        public int MembershipCatId { get; set; }
        public short Status { get; set; }
        public int FeeCategoryId { get; set; }
        public string FeeInEnglish { get; set; }

        public virtual FeeCategory FeeCategory { get; set; }
        public virtual MembershipCategory MembershipCat { get; set; }
        public virtual ICollection<Renewal> Renewal { get; set; }
    }
}
