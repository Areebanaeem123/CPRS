using System;
using System.Collections.Generic;

namespace CPRS_Data_Access_Layer.Models
{
    public partial class City
    {
        public City()
        {
            Address = new HashSet<Address>();
        }

        public long Id { get; set; }
        public long RegionId { get; set; }
        public int CountryId { get; set; }
        public string Name { get; set; }
        public short? Status { get; set; }

        public virtual Country Country { get; set; }
        public virtual Region Region { get; set; }
        public virtual ICollection<Address> Address { get; set; }
    }
}
