using System;
using System.Collections.Generic;

namespace CPRS_Data_Access_Layer.Models
{
    public partial class Address
    {
        public Address()
        {
            DegreeAwardingInstitute = new HashSet<DegreeAwardingInstitute>();
            Institute = new HashSet<Institute>();
            PersonDomicileDetail = new HashSet<Person>();
            PersonMailingAddress = new HashSet<Person>();
        }

        public int Id { get; set; }
        public string? Address1 { get; set; }
        public long? CityId { get; set; }
        public int? DistrictId { get; set; }
        public long? RegionId { get; set; }
        public int? CountryId { get; set; }
        public short Status { get; set; }
        public bool? IsDone { get; set; }

        public virtual City City { get; set; }
        public virtual Country Country { get; set; }
        public virtual District District { get; set; }
        public virtual Region Region { get; set; }
        public virtual ICollection<DegreeAwardingInstitute> DegreeAwardingInstitute { get; set; }
        public virtual ICollection<Institute> Institute { get; set; }
        public virtual ICollection<Person> PersonDomicileDetail { get; set; }
        public virtual ICollection<Person> PersonMailingAddress { get; set; }
    }
}
