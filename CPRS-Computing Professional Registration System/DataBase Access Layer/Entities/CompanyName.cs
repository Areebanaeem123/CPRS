using System;
using System.Collections.Generic;

namespace CPRS_Data_Access_Layer.Models
{
    public partial class CompanyName
    {
        public CompanyName()
        {
            JobExperience = new HashSet<JobExperience>();
        }

        public int Id { get; set; }
        public string Name { get; set; }
        public short Status { get; set; }

        public virtual ICollection<JobExperience> JobExperience { get; set; }
    }
}
