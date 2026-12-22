using System;
using System.Collections.Generic;

namespace CPRS_Data_Access_Layer.Models
{
    public partial class PersonPhoto
    {
        public int Id { get; set; }
        public int PersonId { get; set; }
        public byte[] Photo { get; set; }
        public DateTime EntryDate { get; set; }
        public short Status { get; set; }

        public virtual Person Person { get; set; }
    }
}
