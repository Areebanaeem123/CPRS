using System;
using System.Collections.Generic;

namespace CPRS_Data_Access_Layer.Models
{
    public partial class RegisteredMembership
    {
        public RegisteredMembership()
        {
            Card = new HashSet<Card>();
            RegMembershipDuration = new HashSet<RegMembershipDuration>();
            Renewal = new HashSet<Renewal>();
        }

        public int Id { get; set; }
        public int PersonId { get; set; }
        public string RegNumber { get; set; }
        public short Status { get; set; }
        public int ApplicationId { get; set; }
        public DateTime EntryDate { get; set; }
        public string RegYear { get; set; }
        public string RegType { get; set; }
        public string RegFullNumber { get; set; }

        public virtual MembershipApplication Application { get; set; }
        public virtual Person Person { get; set; }
        public virtual ICollection<Card> Card { get; set; }
        public virtual ICollection<RegMembershipDuration> RegMembershipDuration { get; set; }
        public virtual ICollection<Renewal> Renewal { get; set; }
    }
}
