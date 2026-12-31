using System;
using System.Collections.Generic;

namespace CPRS_Data_Access_Layer.Models
{
    public partial class MembershipApplication
    {
        public MembershipApplication()
        {
            BankDetails = new HashSet<BankDetails>();
            MemChangeSet = new HashSet<MemChangeSet>();
            MemUnderGraduateQualification = new HashSet<MemUnderGraduateQualification>();
            MemberShipDuration = new HashSet<MemberShipDuration>();
            MembershipGraduateQualification = new HashSet<MembershipGraduateQualification>();
            RegisteredMembership = new HashSet<RegisteredMembership>();
        }

        public int Id { get; set; }
        public int PersonId { get; set; }
        public int MembershipCatId { get; set; }
        public DateTime CreatedDate { get; set; }
        public bool? AccreditatedInstitute { get; set; }
        public int? RegStudId { get; set; }
        public int? MemJobExperienceId { get; set; }
        public short? Status { get; set; }
        public bool? IsUrgent { get; set; }
        public bool? Islocked { get; set; }
        public string? Comments { get; set; }
        public int? VerificationStatus { get; set; }

        public virtual MembershipJobExperience MemJobExperience { get; set; }
        public virtual MembershipCategory MembershipCat { get; set; }
        public virtual Person Person { get; set; }
        public virtual ICollection<BankDetails> BankDetails { get; set; }
        public virtual ICollection<MemChangeSet> MemChangeSet { get; set; }
        public virtual ICollection<MemUnderGraduateQualification> MemUnderGraduateQualification { get; set; }
        public virtual ICollection<MemberShipDuration> MemberShipDuration { get; set; }
        public virtual ICollection<MembershipGraduateQualification> MembershipGraduateQualification { get; set; }
        public virtual ICollection<RegisteredMembership> RegisteredMembership { get; set; }
    }
}
