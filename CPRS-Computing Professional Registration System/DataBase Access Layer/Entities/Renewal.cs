using System;
using System.Collections.Generic;

namespace CPRS_Data_Access_Layer.Models
{
    public partial class Renewal
    {
        public Renewal()
        {
            BankDetails = new HashSet<BankDetails>();
        }

        public int Id { get; set; }
        public int RegMemId { get; set; }
        public int? MemFeeId { get; set; }
        public DateTime? EntryDate { get; set; }
        public short? Status { get; set; }

        public virtual MembershipFee MemFee { get; set; }
        public virtual RegisteredMembership RegMem { get; set; }
        public virtual ICollection<BankDetails> BankDetails { get; set; }
    }
}
