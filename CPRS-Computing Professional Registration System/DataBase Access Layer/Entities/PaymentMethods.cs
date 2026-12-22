using System;
using System.Collections.Generic;

namespace CPRS_Data_Access_Layer.Models
{
    public partial class PaymentMethods
    {
        public PaymentMethods()
        {
            BankDetails = new HashSet<BankDetails>();
        }

        public int Id { get; set; }
        public string Name { get; set; }
        public short Status { get; set; }

        public virtual ICollection<BankDetails> BankDetails { get; set; }
    }
}
