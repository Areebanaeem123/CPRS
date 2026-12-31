using System;
using System.Collections.Generic;

namespace CPRS_Data_Access_Layer.Models
{
    public partial class DegreeAwardingInstitute
    {
        public DegreeAwardingInstitute()
        {
            GraduateQualification = new HashSet<GraduateQualification>();
            Institute = new HashSet<Institute>();
        }

        public int Id { get; set; }
        public string Name { get; set; }
        public string Sector { get; set; }
        public int? CharterId { get; set; }
        public DateTime Yoe { get; set; }
        public bool HecRegonized { get; set; }
        public int? AddressId { get; set; }
        public string PhoneNumber { get; set; }
        public string FaxNumber { get; set; }
        public string Weburl { get; set; }
        public string Email { get; set; }
        public string HecUrl { get; set; }
        public short? Status { get; set; }

        public virtual Address Address { get; set; }
        public virtual Daicharter Charter { get; set; }
        public virtual ICollection<GraduateQualification> GraduateQualification { get; set; }
        public virtual ICollection<Institute> Institute { get; set; }
    }
}
