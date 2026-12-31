using DTO.DropDown;
using System;
using System.Collections.Generic;
using System.Text;

namespace Interfaces.Institute
{
    public interface IInstituteBL
    {
        List<DropDownList> GetAllInstitute();
        List<DropDownList> GetAllDegreeAwardingInstitute();
    }
}
