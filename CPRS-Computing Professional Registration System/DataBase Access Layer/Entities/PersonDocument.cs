using System;
using System.Collections.Generic;

namespace CPRS_Data_Access_Layer.Models
{
    public partial class PersonDocument
    {
        public int Id { get; set; }
        public int PersonId { get; set; }
        public byte[] CnicFront { get; set; }
        public byte[]? CnicBack { get; set; }
        public DateTime EntryDate { get; set; }
        public short Status { get; set; }
        public bool? IsDone { get; set; }

        public virtual Person Person { get; set; }
    }
}
