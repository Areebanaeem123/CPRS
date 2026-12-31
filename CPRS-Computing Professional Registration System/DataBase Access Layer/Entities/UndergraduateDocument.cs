using System;
using System.Collections.Generic;

namespace CPRS_Data_Access_Layer.Models
{
    public partial class UndergraduateDocument
    {
        public int Id { get; set; }
        public int UndergraduateId { get; set; }
        public byte[] MarkSheet { get; set; }
        public byte[]? Certificate { get; set; }
        public DateTime EntryDate { get; set; }
        public short Status { get; set; }

        public virtual UndergraduateQualification Undergraduate { get; set; }
    }
}
