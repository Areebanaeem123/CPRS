using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Text;

namespace ReturnCodes
{
     public enum CodesEnum
    {
        [Description("Account Exist but Membership donot Exist")]
        Membership_Donot_Exist=200,
    }
}
