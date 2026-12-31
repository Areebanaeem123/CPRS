using System;
using System.Collections.Generic;

namespace CPRS_Data_Access_Layer.Models
{
    public partial class MemberShipDuration
    {
        public int Id { get; set; }
        public int ApplicationId { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? ExpiryDate { get; set; }
        public bool? IsLifetime { get; set; }
        public DateTime? EntryDate { get; set; }
        public short Status { get; set; }

        public virtual MembershipApplication Application { get; set; }
    }
}
