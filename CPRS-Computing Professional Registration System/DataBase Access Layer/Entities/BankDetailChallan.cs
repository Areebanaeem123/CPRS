using System;
using System.Collections.Generic;

namespace CPRS_Data_Access_Layer.Models
{
    public partial class BankDetailChallan
    {
        public int Id { get; set; }
        public byte[] PaidChallan { get; set; }
        public DateTime EntryDate { get; set; }
        public short? Status { get; set; }
        public int BankDetailId { get; set; }

        public virtual BankDetails BankDetail { get; set; }
    }
}
