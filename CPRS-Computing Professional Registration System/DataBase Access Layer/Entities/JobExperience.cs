using System;
using System.Collections.Generic;

namespace CPRS_Data_Access_Layer.Models
{
    public partial class JobExperience
    {
        public int Id { get; set; }
        public int PersonId { get; set; }
        public string? FYPName { get; set; }
        public int? CompanyId { get; set; }
        public string? OtherCompanyName { get; set; }
        public string? Designation { get; set; }
        public int? ContractTypeId { get; set; }
        public string? ContactNo { get; set; }
        public int? MinSalary { get; set; }
        public int? MaxSalary { get; set; }
        public double? ExperienceInYear { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? Enddate { get; set; }
        public short? Status { get; set; }
        public bool? IsLocked { get; set; }

        public virtual CompanyName? Company { get; set; }
        public virtual Person Person { get; set; }
    }
}
