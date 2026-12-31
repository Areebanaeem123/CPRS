using System;
using System.Collections.Generic;

namespace CPRS_Data_Access_Layer.Models
{
    public partial class Country
    {
        public Country()
        {
            Address = new HashSet<Address>();
            City = new HashSet<City>();
            Region = new HashSet<Region>();
        }

        public int Id { get; set; }
        public string Name { get; set; }
        public string Code { get; set; }
        public short? Status { get; set; }

        public virtual ICollection<Address> Address { get; set; }
        public virtual ICollection<City> City { get; set; }
        public virtual ICollection<Region> Region { get; set; }
    }
}
