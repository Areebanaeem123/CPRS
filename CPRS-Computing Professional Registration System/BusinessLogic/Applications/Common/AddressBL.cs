using DTO.DropDown;
using System;
using System.Collections.Generic;
using System.Text;
using CPRS_Data_Access_Layer.Models;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using Interfaces.Address;
using ReturnCodes;
namespace CPRS_Business_Logic.AddressBL
{
    public class AddressBL : IAddressBL
    {
        private const long PakistanCountryId = 165;
        private readonly IDbContextFactory<CPRS_DatabaseContext> _dbContextFactory;

        public AddressBL(IDbContextFactory<CPRS_DatabaseContext> dbContextFactory)
        {
            _dbContextFactory = dbContextFactory;
        }

        public List<DropDownList> GetAllCountryList()
        {
            using (var db = _dbContextFactory.CreateDbContext())
            {
                return db.Country
                    .AsNoTracking()
                    .Where(m => m.Status == (short)StatusEnum.Active)
                    .OrderBy(m => m.Name)
                    .Select(m => new DropDownList
                    {
                        Id = m.Id,
                        Name = m.Name
                    }).ToList();
            }
        }

        // For Registration page
        public List<DropDownList> GetAllCountryExceptPAKList()
        {
            using (var db = _dbContextFactory.CreateDbContext())
            {
                return db.Country
                    .AsNoTracking()
                    .Where(m => m.Id != PakistanCountryId
                        && (!m.Status.HasValue || m.Status == (short)StatusEnum.Active))
                    .OrderBy(m => m.Name)
                    .Select(m => new DropDownList
                    {
                        Id = m.Id,
                        Name = m.Name
                    }).ToList();
            }
        }

        public List<DropDownList> GetAllRegionList(long id)
        {
            using (var db = _dbContextFactory.CreateDbContext())
            {
                return db.Region
                    .AsNoTracking()
                    .Where(m => m.CountryId == id
                        && (!m.Status.HasValue || m.Status == (short)StatusEnum.Active))
                    .OrderBy(m => m.Name)
                    .Select(m => new DropDownList
                    {
                        Id = (int)m.Id,
                        Name = m.Name
                    }).ToList();
            }
        }

        public List<DropDownList> GetAllRegionDistrictsList(long id)
        {
            using (var db = _dbContextFactory.CreateDbContext())
            {
                return db.District
                    .AsNoTracking()
                    .Where(m => m.RegionId == id
                        && (!m.Status.HasValue || m.Status == (short)StatusEnum.Active))
                    .OrderBy(m => m.Name)
                    .Select(m => new DropDownList
                    {
                        Id = (int)m.Id,
                        Name = m.Name
                    }).ToList();
            }
        }

        public List<DropDownList> GetAllRegionCitiesList(long id)
        {
            using (var db = _dbContextFactory.CreateDbContext())
            {
                return db.City
                    .AsNoTracking()
                    .Where(m => m.RegionId == id
                        && (!m.Status.HasValue || m.Status == (short)StatusEnum.Active))
                    .OrderBy(m => m.Name)
                    .Select(m => new DropDownList
                    {
                        Id = (int)m.Id,
                        Name = m.Name
                    }).ToList();
            }
        }
    }
}