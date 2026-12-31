using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CPRS_Computing_Professional_Registration_System.DTOs.Applications.ComputingGraduate
{
    public class AddEmploymentDTO
    {
        public int CompanyId { get; set; }
        public string CompanyName { get; set; }

        public string FYPProjectName { get; set; }
        public string OtherCompanyName { get; set; }

        public int EmploymentTypeId { get; set; }

        public string Designation { get; set; }
        public string ContactNo { get; set; }
        public int MaxSalary { get; set; }
        public int MinSalary { get; set; }

        public DateTime joiningDate { get; set; }
        public DateTime leavingDate { get; set; }

        public int Experience { get; set; }

        public bool IsEmployed { get; set; }

    }
}
