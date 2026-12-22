using DTO.DropDown;
using System;
using System.Collections.Generic;
using System.Text;

namespace Interfaces.Program
{
    public interface IProgramBL
    {
         List<DropDownList> GetAllProgramCaegory();
        IEnumerable<DropDownList> GetFullYearsList();
        List<DropDownList> GetAllBoardList();
        List<DropDownList> GetAllMatricList();
        List<DropDownList> GetAllIntermediateList();
        IEnumerable<DropDownList> GetMatricIntakeYearList();
        IEnumerable<DropDownList> GetMatricPassingYearList();
        IEnumerable<DropDownList> GetIntermediatePassingYearList();
        IEnumerable<DropDownList> GetIntermediateIntakeYearList();


        // CompanyName Dropdown Form Employment
        IEnumerable<DropDownList> GetCompanyName();

    }
}
