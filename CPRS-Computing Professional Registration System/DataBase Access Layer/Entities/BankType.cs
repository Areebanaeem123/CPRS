using System;
using System.Collections.Generic;

namespace CPRS_Data_Access_Layer.Models
{
    public partial class BankType
    {
        public BankType()
        {
            BankDetailsBankType = new HashSet<BankDetails>();
            BankDetailsTransferFromNavigation = new HashSet<BankDetails>();
        }

        public int Id { get; set; }
        public string Name { get; set; }
        public short Status { get; set; }
        public bool? IsUsed { get; set; }
        public string Branch { get; set; }
        public string AccountNo { get; set; }

        public virtual ICollection<BankDetails> BankDetailsBankType { get; set; }
        public virtual ICollection<BankDetails> BankDetailsTransferFromNavigation { get; set; }
    }
}
