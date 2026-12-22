using DTO.DropDown;
using Interfaces.Program;
using System;
using System.Collections.Generic;
using CPRS_Data_Access_Layer.Models;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using ReturnCodes;

namespace CPRS_Business_Logic.Program
{
    public class ProgramBL: IProgramBL
    {
        public List<DropDownList> GetAllProgramCaegory()
        {
            using (CPRS_DatabaseContext db = new CPRS_DatabaseContext())
            {
                return db.ProgramCategory
                    .AsNoTracking()
                    .Where(m => m.Status == (short)StatusEnum.Active
                        && m.ProgramLevel.Status == (short)StatusEnum.Active
                        && m.ProgramLevel.StudyYears == 16)
                    .Select(m => new DropDownList
                {
                    Id = m.Id,
                    Name = m.Name,
                }).ToList();
            }
        }
        public IEnumerable<DropDownList> GetFullYearsList()
        {
            var temp = Enumerable.Range(1975, (DateTime.Now.Year -3) - 1975).Reverse().Select(i => new DropDownList { Id = i, Name = i.ToString() });
            return temp;
        }
        public IEnumerable<DropDownList> GetMatricPassingYearList()
        {
            var temp= Enumerable.Range(1975, (DateTime.Now.Year -5) - 1975).Reverse().Select(i => new DropDownList { Id = i, Name = i.ToString() });
            return temp;
        }
        public IEnumerable<DropDownList> GetMatricIntakeYearList()
        {
            var temp = Enumerable.Range(1975, (DateTime.Now.Year - 7) - 1975).Reverse().Select(i => new DropDownList { Id = i, Name = i.ToString() });
            return temp;
        }
        public IEnumerable<DropDownList> GetIntermediateIntakeYearList()
        {
            var temp = Enumerable.Range(1975, (DateTime.Now.Year - 5) - 1975).Reverse().Select(i => new DropDownList { Id = i, Name = i.ToString() });
            return temp;
        }
        public IEnumerable<DropDownList> GetIntermediatePassingYearList()
        {
            var temp = Enumerable.Range(1975, (DateTime.Now.Year - 3) - 1975).Reverse().Select(i => new DropDownList { Id = i, Name = i.ToString() });
            return temp;
        }
        public List<DropDownList> GetAllBoardList()
        {
            using (CPRS_DatabaseContext db = new CPRS_DatabaseContext())
            {
                return db.Board
                    .AsNoTracking()
                    .Where(m => m.Status == (short)StatusEnum.Active)
                    .OrderBy(m => m.Name)
                    .Select(m => new DropDownList
                {
                    Id = m.Id,
                    Name = m.Name,
                }).ToList();
            }
        }
        public List<DropDownList> GetAllMatricList()
        {
            using (CPRS_DatabaseContext db = new CPRS_DatabaseContext())
            {
                return db.ProgramCategory
                    .AsNoTracking()
                    .Where(m => m.Status == (short)StatusEnum.Active
                        && m.ProgramLevel.Status == (short)StatusEnum.Active
                        && m.ProgramLevel.StudyYears == 10)
                    .OrderBy(m => m.Name)
                    .Select(n => new DropDownList
                {
                    Id = n.Id,
                    Name = n.Name,
                }).ToList();
            }
        }
        public List<DropDownList> GetAllIntermediateList()
        {
            using (CPRS_DatabaseContext db = new CPRS_DatabaseContext())
            {
                return db.ProgramCategory
                    .AsNoTracking()
                    .Where(m => m.Status == (short)StatusEnum.Active
                        && m.ProgramLevel.Status == (short)StatusEnum.Active
                        && m.ProgramLevel.StudyYears == 12)
                    .OrderBy(m => m.Name)
                    .Select(n => new DropDownList
                {
                    Id = n.Id,
                    Name = n.Name,
                }).ToList();
            }
        }
   
        public IEnumerable<DropDownList> GetCompanyName()
        {
            using (CPRS_DatabaseContext db = new CPRS_DatabaseContext())
            {
                return db.CompanyName
                    .AsNoTracking()
                    .Where(m => m.Status == (short)StatusEnum.Active)
                    .OrderBy(m => m.Name)
                    .Select(n => new DropDownList
                {
                    Id = n.Id,
                    Name = n.Name,
                }).ToList();
            }
        }


    }
}
