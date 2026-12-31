using System;
using System.Collections.Generic;

namespace CPRS_Data_Access_Layer.Models
{
    public partial class District
    {
        public District()
        {
            Address = new HashSet<Address>();
        }

        public int Id { get; set; }
        public string Name { get; set; }
        public long RegionId { get; set; }
        public short? Status { get; set; }

        public virtual Region Region { get; set; }
        public virtual ICollection<Address> Address { get; set; }
    }
}
