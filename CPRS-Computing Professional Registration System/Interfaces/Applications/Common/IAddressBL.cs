using DTO.DropDown;
using System;
using System.Collections.Generic;
using System.Text;

namespace Interfaces.Address
{
    public interface IAddressBL
    {
        List<DropDownList> GetAllCountryList();
        List<DropDownList> GetAllCountryExceptPAKList();
        List<DropDownList> GetAllRegionList(long id);
        List<DropDownList> GetAllRegionDistrictsList(long id);
        List<DropDownList> GetAllRegionCitiesList(long id);
    }
}
