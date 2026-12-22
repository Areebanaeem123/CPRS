using System;
using System.Collections.Generic;

namespace CPRS_Data_Access_Layer.Models
{
    public partial class RegMembershipDuration
    {
        public int Id { get; set; }
        public int RegMembershipId { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime? ExpiryDate { get; set; }
        public bool IsLifeTime { get; set; }
        public short? Status { get; set; }

        public virtual RegisteredMembership RegMembership { get; set; }
    }
}
