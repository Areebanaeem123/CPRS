using System;
using System.Collections.Generic;

namespace CPRS_Data_Access_Layer.Models
{
    public partial class Region
    {
        public Region()
        {
            Address = new HashSet<Address>();
            City = new HashSet<City>();
            Daicharter = new HashSet<Daicharter>();
            District = new HashSet<District>();
        }

        public long Id { get; set; }
        public string Name { get; set; }
        public int CountryId { get; set; }
        public short? Status { get; set; }

        public virtual Country Country { get; set; }
        public virtual ICollection<Address> Address { get; set; }
        public virtual ICollection<City> City { get; set; }
        public virtual ICollection<Daicharter> Daicharter { get; set; }
        public virtual ICollection<District> District { get; set; }
    }
}
