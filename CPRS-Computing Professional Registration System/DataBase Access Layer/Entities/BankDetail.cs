using System;
using System.Collections.Generic;

namespace CPRS_Data_Access_Layer.Models
{
    public partial class BankDetail
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public short? Status { get; set; }
    }
}
