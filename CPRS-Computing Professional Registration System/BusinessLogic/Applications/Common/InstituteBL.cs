using Interfaces.Institute;
using System;
using System.Collections.Generic;
using CPRS_Data_Access_Layer.Models;
using DTO.DropDown;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using ReturnCodes;

namespace CPRS_Business_Logic.Institute
{
    public class InstituteBL: IInstituteBL
    {
        public List<DropDownList> GetAllInstitute()
        {
            using (CPRS_DatabaseContext db = new CPRS_DatabaseContext())
            {
                return db.Institute
                    .AsNoTracking()
                    .Where(m => m.Status == null || m.Status == (short)StatusEnum.Active)
                    .Select(m => new DropDownList
                {
                    Id = m.Id,
                    Name = m.Name,
                }).OrderBy(z=>z.Name).ToList();
            }
        }
        public List<DropDownList> GetAllDegreeAwardingInstitute()
        {
            using (CPRS_DatabaseContext db = new CPRS_DatabaseContext())
            {
                return db.DegreeAwardingInstitute
                    .AsNoTracking()
                    .Where(m => m.Status == (short)StatusEnum.Active)
                    .Select(m => new DropDownList
                {
                    Id = m.Id,
                    Name = m.Name,
                }).OrderBy(z=>z.Name).ToList();
            }
        }
        
    }
}
