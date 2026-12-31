using System;
using System.Collections.Generic;

namespace CPRS_Data_Access_Layer.Models
{
    public partial class Institute
    {
        public Institute()
        {
            GraduateQualification = new HashSet<GraduateQualification>();
        }

        public int Id { get; set; }
        public string Name { get; set; }
        public int? DegreeAwardingInstituteId { get; set; }
        public DateTime? Yoe { get; set; }
        public int? AddressId { get; set; }
        public string PhoneNumber { get; set; }
        public string FaxNumber { get; set; }
        public bool IsAffiliated { get; set; }
        public string WebUrl { get; set; }
        public string PostalCode { get; set; }
        public string Email { get; set; }
        public short? Status { get; set; }
        public int? Aasid { get; set; }

        public virtual Address Address { get; set; }
        public virtual DegreeAwardingInstitute DegreeAwardingInstitute { get; set; }
        public virtual ICollection<GraduateQualification> GraduateQualification { get; set; }
    }
}
