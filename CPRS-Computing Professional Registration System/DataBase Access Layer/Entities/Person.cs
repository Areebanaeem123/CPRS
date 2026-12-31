#nullable disable
using System;
using System.Collections.Generic;

namespace CPRS_Data_Access_Layer.Models
{
    public partial class Person
    {
        public Person()
        {
            JobExperience = new HashSet<JobExperience>();
            MembershipApplication = new HashSet<MembershipApplication>();
            PersonDocument = new HashSet<PersonDocument>();
            PersonPhoto = new HashSet<PersonPhoto>();
            Qualification = new HashSet<Qualification>();
            RegisteredMembership = new HashSet<RegisteredMembership>();
        }

        public int Id { get; set; }
        public short? Honorifics { get; set; }
        public string Name { get; set; }
        public string FatherName { get; set; }
        public string MotherName { get; set; }
        public short? GenderId { get; set; }
        public string Cnic { get; set; }
        public string PassportNumber { get; set; }
        public DateTime Dob { get; set; }
        public string Email { get; set; }
        public int? MailingAddressId { get; set; }
        public int? DomicileDetailId { get; set; }
        public string Nationality { get; set; }
        public string PhoneNumber { get; set; }
        public short? Religion { get; set; }
        public bool? Islocked { get; set; }
        public short? Status { get; set; }
#nullable enable
        public string? LoginId { get; set; }
#nullable disable
        public bool? IsPakistani { get; set; }
        public bool? IsDone { get; set; }

        public virtual Address DomicileDetail { get; set; }
        public virtual Users Login { get; set; }
        public virtual Address MailingAddress { get; set; }
        public virtual ICollection<JobExperience> JobExperience { get; set; }
        public virtual ICollection<MembershipApplication> MembershipApplication { get; set; }
        public virtual ICollection<PersonDocument> PersonDocument { get; set; }
        public virtual ICollection<PersonPhoto> PersonPhoto { get; set; }
        public virtual ICollection<Qualification> Qualification { get; set; }
        public virtual ICollection<RegisteredMembership> RegisteredMembership { get; set; }
    }
}
