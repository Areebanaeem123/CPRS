using System;
using System.Collections.Generic;

namespace CPRS_Data_Access_Layer.Models
{
    public partial class MemChangeSet
    {
        public int Id { get; set; }
        public int ApplicationId { get; set; }
        public int MemStatusId { get; set; }
        public int? ApprovedBy { get; set; }
        public string? Comment { get; set; }
        public DateTime? EntryDate { get; set; }
        public short Status { get; set; }
        public bool? IsLatest { get; set; }

        public virtual MembershipApplication Application { get; set; }
        public virtual MembershipStatusLevel MemStatus { get; set; }
    }
}
