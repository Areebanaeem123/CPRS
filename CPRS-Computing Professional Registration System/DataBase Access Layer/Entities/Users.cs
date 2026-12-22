using System;
using System.Collections.Generic;

namespace CPRS_Data_Access_Layer.Models
{
    public partial class Users
    {
        public Users()
        {
            Person = new HashSet<Person>();
            UsersLogins = new HashSet<UsersLogins>();
            UsersRoles = new HashSet<UsersRoles>();
        }

        public string Id { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string UserName { get; set; }
        public string NormalizedUserName { get; set; }
        public string Email { get; set; }
        public string NormalizedEmail { get; set; }
        public bool EmailConfirmed { get; set; }
        public string PasswordHash { get; set; }
        public string PhoneNumber { get; set; }
        public bool PhoneNumberConfirmed { get; set; }
        public string PhotoUrl { get; set; }
        public string Address { get; set; }
        public string ConcurrencyStamp { get; set; }
        public string SecurityStamp { get; set; }
        public DateTime? RegistrationDate { get; set; }
        public DateTime? LastLoginDate { get; set; }
        public bool LockoutEnabled { get; set; }
        public DateTime? LockoutEndDateTimeUtc { get; set; }
        public bool TwoFactorEnabled { get; set; }
        public int AccessFailedCount { get; set; }

        public virtual UsersClaims UsersClaims { get; set; }
        public virtual ICollection<Person> Person { get; set; }
        public virtual ICollection<UsersLogins> UsersLogins { get; set; }
        public virtual ICollection<UsersRoles> UsersRoles { get; set; }
    }
}
