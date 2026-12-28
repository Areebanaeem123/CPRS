using System;
using System.Collections.Generic;

namespace CPRS_Data_Access_Layer.Models
{
    public partial class GraduateDocument
    {
        public int Id { get; set; }
        public int GraduateId { get; set; }
        public byte[]? Transcript1 { get; set; }
        public byte[]? Transcript2 { get; set; }
        public byte[]? Degree { get; set; }
        public DateTime EntryDate { get; set; }
        public short Status { get; set; }

        public virtual GraduateQualification Graduate { get; set; }
    }
}
