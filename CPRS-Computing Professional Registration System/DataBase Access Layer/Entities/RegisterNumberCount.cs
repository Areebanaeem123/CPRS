using System;
using System.Collections.Generic;

namespace CPRS_Data_Access_Layer.Models
{
    public partial class RegisterNumberCount
    {
        public int Id { get; set; }
        public int Count { get; set; }
        public short Status { get; set; }
        public int? CardNumber { get; set; }
        public int? MembershipCatId { get; set; }

        public virtual MembershipCategory MembershipCat { get; set; }
    }
}
