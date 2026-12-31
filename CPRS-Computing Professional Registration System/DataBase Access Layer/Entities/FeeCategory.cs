using System;
using System.Collections.Generic;

namespace CPRS_Data_Access_Layer.Models
{
    public partial class FeeCategory
    {
        public FeeCategory()
        {
            MembershipFee = new HashSet<MembershipFee>();
        }

        public int Id { get; set; }
        public string Name { get; set; }
        public int EnumId { get; set; }
        public short? Status { get; set; }

        public virtual ICollection<MembershipFee> MembershipFee { get; set; }
    }
}
