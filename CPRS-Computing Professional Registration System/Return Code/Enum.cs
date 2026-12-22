using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Text;

namespace ReturnCodes
{
    public enum UserRoleTypeEnum
    {
        Applicant=1,
        Appylying_CG=2,
        Applying_CP=3,
        Applying_CF=4,
        Applying_CA=5,
        Reg_CG=7,
        Reg_CP=8,
        Reg_CF=9,
        Reg_CA=10
    }
    public enum GenderEnum
    {
        Male=1,
        Female=2,
        Transgender=3,
    }
    public enum ReligionEnum
    {
        Islam=1,
        Hinduism =2,
        Christianity =3,
        Other =4
    }
    public enum JsonIconEnum
    {
        [Description("Success")]
        success,
        [Description("Warning")]
        warning,
        [Description("Info")]
        info,
        [Description("Error")]
        error
    }
    public enum EmailConfirmEnum
    {
        Confirmed=1,
        NotConfirmed=2,
        DonotExist=0,
    }
    public enum SessionEnum
    {
        Spring=0,
        Fall=1,
    }
    public enum PersonTitleEnum
    {
         Mr=1,
         Dr=2,
         Ms=3,
         Mrs=4,
         Mx=5,
    }
    public enum FeeCategoryEnum
    {
        OneYear = 1,
        LifeTime = 2,
        CardRenewal = 3,
        OneYearUrgent = 4,
        LifeTimeUrgent=5,

    }

}
