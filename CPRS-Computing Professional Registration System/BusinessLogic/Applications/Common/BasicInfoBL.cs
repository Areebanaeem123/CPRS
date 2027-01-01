using Interfaces.Basic_Information;
using ReturnCodes;
using System;
using System.Collections.Generic;
using System.Text;
using CPRS_Data_Access_Layer.Models;
using System.Linq;
using DTO.JsonModel;
using DTO.Basic_Information;
using DTO.DocumentUpload;
using DTO.Membership;
using DTO.UserStatistics;
using System.IO;
using System.Diagnostics;
using System.Data;
using DTO.Membership;
using CPRS_Business_Logic.Applications.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using System.Threading;
using System.Threading.Tasks;

namespace CPRS_Business_Logic.Basic_Information
{
    public class BasicInfoBL : IBasicInfoBL
    {
        public async Task<BasicInfoReadDTO> GetBasicInfoAsync(string userId, CancellationToken cancellationToken)
        {
            await using var db = new CPRS_DatabaseContext();
            var person = await db.Person
                .AsNoTracking()
                .Where(item => item.LoginId == userId)
                .Select(item => new
                {
                    item.Name,
                    item.FatherName,
                    item.MotherName,
                    item.Cnic,
                    item.PassportNumber,
                    item.Dob,
                    item.Email,
                    item.Nationality,
                    item.PhoneNumber,
                    item.Religion,
                    item.GenderId,
                    item.IsPakistani
                })
                .SingleOrDefaultAsync(cancellationToken);

            if (person is null)
                return new BasicInfoReadDTO();

            var isRejectedCgApplication = CgRejectedApplication.GetLatestRejectedApplicationId(db, userId).HasValue;
            var applicantType = person.IsPakistani
                ?? (!string.IsNullOrWhiteSpace(person.Cnic) ? true
                    : !string.IsNullOrWhiteSpace(person.PassportNumber) ? false : null);

            return new BasicInfoReadDTO
            {
                ApplicantName = person.Name,
                FatherName = person.FatherName,
                MotherName = person.MotherName,
                CNIC = person.Cnic,
                PassportNumber = person.PassportNumber,
                DOB = person.Dob == DateTime.MinValue ? null : person.Dob,
                Email = person.Email,
                NationalityID = person.Nationality,
                PhoneNumber = person.PhoneNumber,
                IsPakistani = applicantType,
                ReligionID = person.Religion,
                GenderID = person.GenderId,
                ApplicantNameLocked = !isRejectedCgApplication && !string.IsNullOrWhiteSpace(person.Name),
                CNICLocked = !isRejectedCgApplication && !string.IsNullOrWhiteSpace(person.Cnic),
                PassportNumberLocked = !isRejectedCgApplication && !string.IsNullOrWhiteSpace(person.PassportNumber),
                EmailLocked = !isRejectedCgApplication && !string.IsNullOrWhiteSpace(person.Email),
                ApplicantTypeLocked = !isRejectedCgApplication && applicantType.HasValue
            };
        }

        public async Task<(int StatusCode, JsonReturnDTO Response)> SaveBasicInfoAsync(
            string userId,
            BasicInfoDTO model,
            CancellationToken cancellationToken)
        {
            if (model is null)
                return Failure(StatusCodes.Status400BadRequest, "Please give Correct Data and a real date of birth.");

            await using var db = new CPRS_DatabaseContext();
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            var isRejectedCgApplication = CgRejectedApplication.GetLatestRejectedApplicationId(db, userId).HasValue;

            var person = await db.Person
                .AsNoTracking()
                .Where(item => item.LoginId == userId)
                .Select(item => new
                {
                    item.Id,
                    item.Islocked,
                    item.Name,
                    item.FatherName,
                    item.MotherName,
                    item.Cnic,
                    item.PassportNumber,
                    item.Dob,
                    item.Email,
                    item.Nationality,
                    item.PhoneNumber,
                    item.Religion,
                    item.GenderId,
                    item.IsPakistani
                })
                .SingleOrDefaultAsync(cancellationToken);

            if (person?.Islocked == true && !isRejectedCgApplication)
                return Failure(StatusCodes.Status409Conflict, "your Personnal information is locked");

            var currentApplicantType = person?.IsPakistani
                ?? (person is null ? null
                    : !string.IsNullOrWhiteSpace(person.Cnic) ? true
                    : !string.IsNullOrWhiteSpace(person.PassportNumber) ? false : null);

            if (!isRejectedCgApplication && person is not null
                && (HasLockedValueChanged(person.Name, model.ApplicantName)
                    || HasLockedValueChanged(person.Cnic, model.CNIC)
                    || HasLockedValueChanged(person.PassportNumber, model.PassportNumber)
                    || HasLockedValueChanged(person.Email, model.Email)
                    || (currentApplicantType.HasValue && model.IsPakistani.HasValue && currentApplicantType.Value != model.IsPakistani.Value)))
            {
                return Failure(StatusCodes.Status409Conflict, "Name, identity number, email, and applicant type cannot be changed once saved.");
            }

            var applicantName = PreserveExistingWhenEmpty(model.ApplicantName, person?.Name);
            var fatherName = PreserveExistingWhenEmpty(model.FatherName, person?.FatherName);
            var motherName = PreserveExistingWhenEmpty(model.MotherName, person?.MotherName);
            var email = PreserveExistingWhenEmpty(model.Email, person?.Email);
            var isPakistani = model.IsPakistani ?? currentApplicantType;
            var nationality = isPakistani == true ? "Pakistani" : PreserveExistingWhenEmpty(model.NationalityID, person?.Nationality);
            var phoneNumber = PreserveExistingWhenEmpty(model.PhoneNumber, person?.PhoneNumber);
            var cnic = PreserveExistingWhenEmpty(model.CNIC, person?.Cnic);
            var passportNumber = PreserveExistingWhenEmpty(model.PassportNumber, person?.PassportNumber);
            var dob = model.DOB == DateTime.MinValue ? person?.Dob ?? DateTime.MinValue : model.DOB;
            var religionId = model.ReligionID == 0 ? person?.Religion ?? 0 : (short?)model.ReligionID;
            var genderId = model.GenderID == 0 ? person?.GenderId ?? 0 : (short?)model.GenderID;

            if (dob != DateTime.MinValue && dob.Year > DateTime.UtcNow.Year - 15)
                return Failure(StatusCodes.Status400BadRequest, "You must be at least 15 years old.");

            if (string.IsNullOrWhiteSpace(applicantName)
                || applicantName.Length > 100
                || string.IsNullOrWhiteSpace(fatherName)
                || fatherName.Length > 100
                || string.IsNullOrWhiteSpace(motherName)
                || motherName.Length > 100
                || string.IsNullOrWhiteSpace(email)
                || email.Length > 64
                || string.IsNullOrWhiteSpace(phoneNumber)
                || phoneNumber.Length > 30
                || string.IsNullOrWhiteSpace(nationality)
                || nationality.Length > 100
                || dob == DateTime.MinValue
                || dob.Date >= DateTime.UtcNow.Date
                || !isPakistani.HasValue
                || (isPakistani == true && string.IsNullOrWhiteSpace(cnic))
                || (isPakistani == false && string.IsNullOrWhiteSpace(passportNumber))
                || !Enum.IsDefined(typeof(GenderEnum), (int)genderId.GetValueOrDefault())
                || !Enum.IsDefined(typeof(ReligionEnum), (int)religionId.GetValueOrDefault()))
            {
                return Failure(StatusCodes.Status400BadRequest, "Please give Correct Data and a real date of birth.");
            }

            var applicantRoleId = await db.Roles
                .AsNoTracking()
                .Where(role => role.Name == "Applicant")
                .Select(role => role.Id)
                .SingleOrDefaultAsync(cancellationToken);
            if (string.IsNullOrWhiteSpace(applicantRoleId))
                return Failure(StatusCodes.Status500InternalServerError, "Applicant role is not configured.");

            var hasApplicantRole = await db.UsersRoles
                .AnyAsync(item => item.UserId == userId && item.RoleId == applicantRoleId, cancellationToken);
            var needsSave = false;

            if (person is null)
            {
                db.Person.Add(new Person
                {
                    Name = applicantName.Trim(),
                    FatherName = fatherName.Trim(),
                    MotherName = motherName.Trim(),
                    Cnic = cnic,
                    PassportNumber = passportNumber,
                    Dob = dob,
                    Email = email.Trim(),
                    Nationality = nationality.Trim(),
                    PhoneNumber = phoneNumber.Trim(),
                    Religion = religionId,
                    GenderId = genderId,
                    IsPakistani = isPakistani,
                    IsDone = true,
                    LoginId = userId
                });
                needsSave = true;
            }
            else
            {
                var affected = await db.Person
                    .Where(item => item.Id == person.Id
                        && (isRejectedCgApplication || item.Islocked != true)
                        && item.Name == person.Name
                        && item.FatherName == person.FatherName
                        && item.MotherName == person.MotherName
                        && item.Cnic == person.Cnic
                        && item.PassportNumber == person.PassportNumber
                        && item.Dob == person.Dob
                        && item.Email == person.Email
                        && item.Nationality == person.Nationality
                        && item.PhoneNumber == person.PhoneNumber
                        && item.Religion == person.Religion
                        && item.GenderId == person.GenderId
                        && item.IsPakistani == person.IsPakistani)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(item => item.Name, applicantName.Trim())
                        .SetProperty(item => item.FatherName, fatherName.Trim())
                        .SetProperty(item => item.MotherName, motherName.Trim())
                        .SetProperty(item => item.Cnic, cnic)
                        .SetProperty(item => item.PassportNumber, passportNumber)
                        .SetProperty(item => item.Dob, dob)
                        .SetProperty(item => item.Email, email.Trim())
                        .SetProperty(item => item.Nationality, nationality.Trim())
                        .SetProperty(item => item.PhoneNumber, phoneNumber.Trim())
                        .SetProperty(item => item.Religion, religionId)
                        .SetProperty(item => item.GenderId, genderId)
                        .SetProperty(item => item.IsPakistani, isPakistani)
                        .SetProperty(item => item.IsDone, true), cancellationToken);

                if (affected == 0)
                    return Failure(StatusCodes.Status409Conflict, "Person information changed while saving basic information.");
            }

            if (!hasApplicantRole)
            {
                db.UsersRoles.Add(new UsersRoles { UserId = userId, RoleId = applicantRoleId });
                needsSave = true;
            }

            if (needsSave)
                await db.SaveChangesAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);
            return Success("Data is Successfully Saved");
        }

        private static bool HasLockedValueChanged(string? savedValue, string? submittedValue) =>
            !string.IsNullOrWhiteSpace(savedValue)
            && !string.IsNullOrWhiteSpace(submittedValue)
            && !string.Equals(savedValue.Trim(), submittedValue.Trim(), StringComparison.OrdinalIgnoreCase);

        private static string? PreserveExistingWhenEmpty(string? submittedValue, string? savedValue) =>
            string.IsNullOrWhiteSpace(submittedValue) ? savedValue : submittedValue.Trim();

        public async Task<MailingInfoReadDTO> GetMailingInfoAsync(string userId, CancellationToken cancellationToken)
        {
            await using var db = new CPRS_DatabaseContext();
            var isRejectedCgApplication = CgRejectedApplication.GetLatestRejectedApplicationId(db, userId).HasValue;
            return await db.Person
                .AsNoTracking()
                .Where(item => item.LoginId == userId)
                .Select(item => new MailingInfoReadDTO
                {
                    Address = item.MailingAddress == null ? null : item.MailingAddress.Address1,
                    CityID = item.MailingAddress == null ? 0 : (int)(item.MailingAddress.CityId ?? 0),
                    DistrictID = item.MailingAddress == null ? 0 : item.MailingAddress.DistrictId ?? 0,
                    ProvinceID = item.MailingAddress == null ? 0 : (int)(item.MailingAddress.RegionId ?? 0),
                    CountryID = item.MailingAddress == null ? 0 : item.MailingAddress.CountryId ?? 0,
                    IsLocked = item.Islocked == true && !isRejectedCgApplication
                })
                .SingleOrDefaultAsync(cancellationToken)
                ?? new MailingInfoReadDTO();
        }

        public async Task<(int StatusCode, JsonReturnDTO Response)> SaveMailingInfoAsync(
            string userId,
            MailingInfoDTO model,
            CancellationToken cancellationToken)
        {
            if (model is null
                || string.IsNullOrWhiteSpace(model.Address)
                || model.Address.Length > 400
                || model.CountryID < 0
                || model.CityID < 0
                || model.DistrictID < 0
                || model.ProvinceID < 0)
                return Failure(StatusCodes.Status400BadRequest, "Please give Correct Data");

            await using var db = new CPRS_DatabaseContext();
            var isRejectedCgApplication = CgRejectedApplication.GetLatestRejectedApplicationId(db, userId).HasValue;
            var person = await db.Person
                .AsNoTracking()
                .Where(item => item.LoginId == userId)
                .Select(item => new
                {
                    item.Id,
                    item.Islocked,
                    item.MailingAddressId,
                    MailingAddress = item.MailingAddress == null ? null : new
                    {
                        item.MailingAddress.Address1,
                        item.MailingAddress.CityId,
                        item.MailingAddress.DistrictId,
                        item.MailingAddress.RegionId,
                        item.MailingAddress.CountryId,
                        item.MailingAddress.IsDone
                    }
                })
                .SingleOrDefaultAsync(cancellationToken);

            if (person is null)
                return Failure(StatusCodes.Status404NotFound, "Unable to save the data.");
            if (person.Islocked == true && !isRejectedCgApplication)
                return Failure(StatusCodes.Status409Conflict, "your Personnal information is locked");

            if (person.MailingAddressId is null)
            {
                var address = new Address
                {
                    Address1 = model.Address,
                    CountryId = model.CountryID == 0 ? 165 : model.CountryID,
                    IsDone = true
                };

                if (model.CityID != 0 && model.DistrictID != 0 && model.ProvinceID != 0)
                {
                    address.CityId = model.CityID;
                    address.DistrictId = model.DistrictID;
                    address.RegionId = model.ProvinceID;
                }

                await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
                db.Address.Add(address);
                await db.SaveChangesAsync(cancellationToken);

                var linked = await db.Person
                    .Where(item => item.Id == person.Id
                        && (item.Islocked != true || isRejectedCgApplication)
                        && item.MailingAddressId == null)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(item => item.MailingAddressId, address.Id), cancellationToken);

                if (linked == 0)
                    return Failure(StatusCodes.Status409Conflict, "Person information changed while saving mailing information.");

                await transaction.CommitAsync(cancellationToken);
                return Success("Your data has been saved successfully");
            }

            if (person.MailingAddress is null)
                return Failure(StatusCodes.Status409Conflict, "Mailing address data is unavailable.");

            var existingAddress = person.MailingAddress;
            var clearLocation = !model.IsPakistani && model.CountryID != 165;
            var hasAllLocationIds = model.CityID != 0 && model.DistrictID != 0 && model.ProvinceID != 0;
            var countryId = model.CountryID != 0 ? model.CountryID : existingAddress.CountryId;
            var cityId = clearLocation
                ? (long?)null
                : hasAllLocationIds ? model.CityID : existingAddress.CityId;
            var districtId = clearLocation
                ? (int?)null
                : hasAllLocationIds ? model.DistrictID : existingAddress.DistrictId;
            var regionId = clearLocation
                ? (long?)null
                : hasAllLocationIds ? model.ProvinceID : existingAddress.RegionId;

            var affected = await db.Address
                .Where(address => address.Id == person.MailingAddressId.Value
                    && address.PersonMailingAddress.Any(item => item.Id == person.Id && (item.Islocked != true || isRejectedCgApplication))
                    && address.Address1 == existingAddress.Address1
                    && address.CityId == existingAddress.CityId
                    && address.DistrictId == existingAddress.DistrictId
                    && address.RegionId == existingAddress.RegionId
                    && address.CountryId == existingAddress.CountryId
                    && address.IsDone == existingAddress.IsDone)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(address => address.Address1, model.Address)
                    .SetProperty(address => address.CountryId, countryId)
                    .SetProperty(address => address.CityId, cityId)
                    .SetProperty(address => address.DistrictId, districtId)
                    .SetProperty(address => address.RegionId, regionId)
                    .SetProperty(address => address.IsDone, true), cancellationToken);

            return affected == 0
                ? Failure(StatusCodes.Status409Conflict, "Person information changed while saving mailing information.")
                : Success("Your data has been saved successfully");
        }
        public async Task<DomicileInfoReadDTO> GetDomicileAddressAsync(string userId, CancellationToken cancellationToken)
        {
            await using var db = new CPRS_DatabaseContext();
            var isRejectedCgApplication = CgRejectedApplication.GetLatestRejectedApplicationId(db, userId).HasValue;
            return await db.Person
                .AsNoTracking()
                .Where(item => item.LoginId == userId)
                .Select(item => new DomicileInfoReadDTO
                {
                    PermanentAddress = item.DomicileDetail == null ? null : item.DomicileDetail.Address1,
                    CityID = item.DomicileDetail == null ? 0 : (int)(item.DomicileDetail.CityId ?? 0),
                    DistrictID = item.DomicileDetail == null ? 0 : item.DomicileDetail.DistrictId ?? 0,
                    DomicileProvinceID = item.DomicileDetail == null ? 0 : (int)(item.DomicileDetail.RegionId ?? 0),
                    CountryID = item.DomicileDetail == null ? 0 : item.DomicileDetail.CountryId ?? 0,
                    IsLocked = item.Islocked == true && !isRejectedCgApplication
                })
                .SingleOrDefaultAsync(cancellationToken)
                ?? new DomicileInfoReadDTO();
        }

        public async Task<(int StatusCode, JsonReturnDTO Response)> SaveDomicileInfoAsync(
            string userId,
            DomicileInfoDTO model,
            CancellationToken cancellationToken)
        {
            if (model is null
                || string.IsNullOrWhiteSpace(model.PermanentAddress)
                || model.PermanentAddress.Length > 400
                || model.CountryID < 0
                || model.CityID < 0
                || model.DistrictID < 0
                || model.DomicileProvinceID < 0
                || (!model.IsPakistani && model.CountryID == 0))
                return Failure(StatusCodes.Status400BadRequest, "Please give Correct Data");

            await using var db = new CPRS_DatabaseContext();
            var isRejectedCgApplication = CgRejectedApplication.GetLatestRejectedApplicationId(db, userId).HasValue;
            var person = await db.Person
                .AsNoTracking()
                .Where(item => item.LoginId == userId)
                .Select(item => new
                {
                    item.Id,
                    item.Islocked,
                    item.DomicileDetailId,
                    DomicileAddress = item.DomicileDetail == null ? null : new
                    {
                        item.DomicileDetail.Address1,
                        item.DomicileDetail.CityId,
                        item.DomicileDetail.DistrictId,
                        item.DomicileDetail.RegionId,
                        item.DomicileDetail.CountryId,
                        item.DomicileDetail.IsDone
                    }
                })
                .SingleOrDefaultAsync(cancellationToken);

            if (person is null)
                return Failure(StatusCodes.Status404NotFound, "Unable to save the data.");
            if (person.Islocked == true && !isRejectedCgApplication)
                return Failure(StatusCodes.Status409Conflict, "your Personnal information is locked");

            var countryId = model.IsPakistani ? 165 : model.CountryID;
            if (person.DomicileDetailId is null)
            {
                if (string.IsNullOrWhiteSpace(model.PermanentAddress))
                    return Failure(StatusCodes.Status400BadRequest, "Please give Correct Data");

                var address = new Address
                {
                    Address1 = model.PermanentAddress,
                    CountryId = countryId,
                    IsDone = true
                };

                if (model.CityID != 0 && model.DistrictID != 0 && model.DomicileProvinceID != 0)
                {
                    address.CityId = model.CityID;
                    address.DistrictId = model.DistrictID;
                    address.RegionId = model.DomicileProvinceID;
                }

                await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
                db.Address.Add(address);
                await db.SaveChangesAsync(cancellationToken);

                var linked = await db.Person
                    .Where(item => item.Id == person.Id
                        && (item.Islocked != true || isRejectedCgApplication)
                        && item.DomicileDetailId == null)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(item => item.DomicileDetailId, address.Id), cancellationToken);

                if (linked == 0)
                    return Failure(StatusCodes.Status409Conflict, "Person information changed while saving domicile information.");

                await transaction.CommitAsync(cancellationToken);
                return Success("Your data has been saved successfully");
            }

            if (person.DomicileAddress is null)
                return Failure(StatusCodes.Status409Conflict, "Domicile address data is unavailable.");

            var existingAddress = person.DomicileAddress;
            var clearLocation = !model.IsPakistani && model.CountryID != 165;
            var hasAllLocationIds = model.CityID != 0 && model.DistrictID != 0 && model.DomicileProvinceID != 0;
            var cityId = clearLocation
                ? (long?)null
                : hasAllLocationIds ? model.CityID : existingAddress.CityId;
            var districtId = clearLocation
                ? (int?)null
                : hasAllLocationIds ? model.DistrictID : existingAddress.DistrictId;
            var regionId = clearLocation
                ? (long?)null
                : hasAllLocationIds ? model.DomicileProvinceID : existingAddress.RegionId;

            var affected = await db.Address
                .Where(address => address.Id == person.DomicileDetailId.Value
                    && address.PersonDomicileDetail.Any(item => item.Id == person.Id && (item.Islocked != true || isRejectedCgApplication))
                    && address.Address1 == existingAddress.Address1
                    && address.CityId == existingAddress.CityId
                    && address.DistrictId == existingAddress.DistrictId
                    && address.RegionId == existingAddress.RegionId
                    && address.CountryId == existingAddress.CountryId
                    && address.IsDone == existingAddress.IsDone)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(address => address.Address1, model.PermanentAddress)
                    .SetProperty(address => address.CountryId, countryId)
                    .SetProperty(address => address.CityId, cityId)
                    .SetProperty(address => address.DistrictId, districtId)
                    .SetProperty(address => address.RegionId, regionId)
                    .SetProperty(address => address.IsDone, true), cancellationToken);

            return affected == 0
                ? Failure(StatusCodes.Status409Conflict, "Person information changed while saving domicile information.")
                : Success("Your data has been saved successfully");
        }
        public JsonReturnDTO SaveUploadDocument(string userId, DocumentUploadDTO model)
        {
            const int maximumImageSizeBytes = 500 * 1024;
            if (model is null)
                return UploadFailure("Select the photo and both CNIC images.");
            if (model.ApplicantPhoto?.Length > maximumImageSizeBytes
                || model.CnicFront?.Length > maximumImageSizeBytes
                || model.CnicBack?.Length > maximumImageSizeBytes)
                return UploadFailure("File must be 500 KB or smaller.");
            if (!IsValidImage(model.ApplicantPhoto, model.ApplicantPhotoContentType)
                || !IsValidImage(model.CnicFront, model.CnicFrontContentType)
                || !IsValidImage(model.CnicBack, model.CnicBackContentType))
                return UploadFailure("Files must be JPG or PNG images.");

                using (CPRS_DatabaseContext db = new CPRS_DatabaseContext())
            using (var trans = db.Database.BeginTransaction())
            {
                try
                {
                    var isRejectedCgApplication = CgRejectedApplication.GetLatestRejectedApplicationId(db, userId).HasValue;
                    var person = db.Person.SingleOrDefault(item => item.LoginId == userId);
                    if (person is null)
                        return UploadFailure("Unable to find the logged-in user's personal record.");
                    if (person.Islocked == true && !isRejectedCgApplication)
                        return UploadFailure("Your personal information is locked.");

                    var today = DateTime.Today;
                    var applicantPhoto = db.PersonPhoto
                        .Where(item => item.PersonId == person.Id)
                        .OrderByDescending(item => item.EntryDate)
                        .ThenByDescending(item => item.Id)
                        .FirstOrDefault();
                    if (applicantPhoto is null)
                    {
                        if (model.ApplicantPhoto is null)
                            return UploadFailure("Upload a profile photo.");
                        db.PersonPhoto.Add(new PersonPhoto
                        {
                            PersonId = person.Id,
                            Photo = model.ApplicantPhoto,
                            EntryDate = today,
                            Status = (short)StatusEnum.Active
                        });
                    }
                    else if (model.ApplicantPhoto is not null)
                    {
                        applicantPhoto.Photo = model.ApplicantPhoto;
                        applicantPhoto.EntryDate = today;
                        applicantPhoto.Status = (short)StatusEnum.Active;
                    }

                    var applicantDocument = db.PersonDocument
                        .Where(item => item.PersonId == person.Id)
                        .OrderByDescending(item => item.EntryDate)
                        .ThenByDescending(item => item.Id)
                        .FirstOrDefault();
                    if (applicantDocument is null)
                    {
                        if (model.CnicFront is null || model.CnicBack is null)
                            return UploadFailure("Upload both the front and back of your CNIC.");
                        db.PersonDocument.Add(new PersonDocument
                        {
                            PersonId = person.Id,
                            CnicFront = model.CnicFront,
                            CnicBack = model.CnicBack,
                            EntryDate = today,
                            IsDone = true,
                            Status = (short)StatusEnum.Active
                        });
                    }
                    else
                    {
                        if (model.CnicFront is not null)
                            applicantDocument.CnicFront = model.CnicFront;
                        if (model.CnicBack is not null)
                            applicantDocument.CnicBack = model.CnicBack;
                        if (model.CnicFront is not null || model.CnicBack is not null)
                        {
                            applicantDocument.EntryDate = today;
                            applicantDocument.IsDone = true;
                            applicantDocument.Status = (short)StatusEnum.Active;
                        }
                        if (applicantDocument.CnicFront is null || applicantDocument.CnicBack is null)
                            return UploadFailure("Upload both the front and back of your CNIC.");
                    }

                    db.SaveChanges();
                    trans.Commit();
                    return new JsonReturnDTO
                    {
                        title = JsonIconEnum.success.ToString(),
                        message = "Uploaded documents have been saved.",
                        icon = JsonIconEnum.success.ToString()
                    };
                }
                catch
                {
                    trans.Rollback();
                    return UploadFailure("Unable to save the uploaded documents.");
                }
            }
        }

        private static bool IsValidImage(byte[]? file, string? contentType)
        {
            if (file is null)
                return contentType is null;
            if (file.Length == 0)
                return false;
            if (contentType == "image/jpeg")
                return file.Length >= 3 && file[0] == 0xFF && file[1] == 0xD8 && file[2] == 0xFF;
            if (contentType == "image/png")
                return file.Length >= 8
                    && file[0] == 0x89 && file[1] == 0x50 && file[2] == 0x4E && file[3] == 0x47
                    && file[4] == 0x0D && file[5] == 0x0A && file[6] == 0x1A && file[7] == 0x0A;
            return false;
        }

        private static string ImageDataUrl(byte[] image)
        {
            var contentType = image.Length >= 8
                && image[0] == 0x89 && image[1] == 0x50 && image[2] == 0x4E && image[3] == 0x47
                && image[4] == 0x0D && image[5] == 0x0A && image[6] == 0x1A && image[7] == 0x0A
                    ? "image/png"
                    : "image/jpeg";
            return $"data:{contentType};base64,{Convert.ToBase64String(image)}";
        }

        private static JsonReturnDTO UploadFailure(string message) => new()
        {
            title = "Error",
            icon = JsonIconEnum.error.ToString(),
            message = message
        };


        public UserStatisticsDTO UserInfoStatistics(string UserId, UserStatisticsDTO model)
        {
            using (CPRS_DatabaseContext db = new CPRS_DatabaseContext())
            {
                var application = db.MembershipApplication
                    .AsNoTracking()
                    .Where(m => m.Person.LoginId == UserId)
                    .OrderByDescending(m => m.CreatedDate)
                    .ThenByDescending(m => m.Id)
                    .Select(m => new
                    {
                        PersonId = m.PersonId,
                        PersonName = m.Person.Name,
                        PhoneNumber = m.Person.PhoneNumber,
                        Email = m.Person.Email,
                        m.CreatedDate,
                        m.Status,
                        SubmittedDate = m.MemChangeSet
                        .Where(status => status.MemStatus.StatusNavigation.EnumId == (short)MemApplicationStatusEnum.Application_Submission
                            && status.IsLatest == true)
                        .OrderByDescending(status => status.Id)
                        .Select(status => status.EntryDate)
                        .FirstOrDefault()
                    })
                .FirstOrDefault();
                if (application == null)
                {
                    return null;
                }

                model.userName = application.PersonName;
                model.phoneNumber = application.PhoneNumber;
                model.emailAddress = application.Email;
                model.AppCreated = application.CreatedDate.ToString("dd MMM yyyy");
                model.AppCurrentStatusEnumID = application.Status.GetValueOrDefault();
                if (application.SubmittedDate.HasValue)
                {
                    model.ApplicationSubmitted = application.SubmittedDate.Value.ToString("dd MMM yyyy");
                }

                var registeredMembership = db.RegisteredMembership
                    .AsNoTracking()
                    .Where(m => m.PersonId == application.PersonId)
                    .OrderByDescending(m => m.EntryDate)
                    .ThenByDescending(m => m.Id)
                    .Select(m => new
                    {
                        m.RegFullNumber,
                        m.EntryDate,
                        Duration = m.RegMembershipDuration
                            .Where(duration => duration.Status == (short)StatusEnum.Active)
                            .OrderByDescending(duration => duration.StartDate)
                            .ThenByDescending(duration => duration.Id)
                            .Select(duration => new { duration.ExpiryDate })
                            .FirstOrDefault(),
                        Card = m.Card
                            .Where(card => card.Status == (short)StatusEnum.Active)
                            .OrderByDescending(card => card.EntryDate)
                            .ThenByDescending(card => card.Id)
                            .Select(card => new { card.EntryDate, card.ExpiryDate, card.CardFullNumber })
                            .FirstOrDefault()
                    })
                    .FirstOrDefault();
                if (registeredMembership == null || registeredMembership.Duration == null)
                {
                    return null;
                }

                model.registrationNo = registeredMembership.RegFullNumber;
                model.registrationDate = registeredMembership.EntryDate.ToString("dd MMM yyyy");

                if (registeredMembership.Duration.ExpiryDate.HasValue)
                {
                    var expiryDate = registeredMembership.Duration.ExpiryDate.Value;
                    model.MembershipExpiry = expiryDate.ToString("dd MMM yyyy");
                    model.RenewAllow = DateTime.Now.Date > expiryDate.Date;
                    model.RenewalApproved = false;
                }
                else
                {
                    model.MembershipExpiry = "Life Time";
                    model.RenewAllow = false;
                }

                if (registeredMembership.Card != null)
                {
                    model.cardAllotDate = registeredMembership.Card.EntryDate.ToString("dd MMM yyyy");
                    if (registeredMembership.Card.ExpiryDate.HasValue)
                    {
                        model.cardExpireDate = registeredMembership.Card.ExpiryDate.Value.ToString("dd MMM yyyy");
                    }
                    model.cardNumber = registeredMembership.Card.CardFullNumber;
                }

                var profilePhoto = db.PersonPhoto
                    .AsNoTracking()
                    .Where(photo => photo.PersonId == application.PersonId
                        && photo.Status == (short)StatusEnum.Active)
                    .OrderByDescending(photo => photo.EntryDate)
                    .ThenByDescending(photo => photo.Id)
                    .Select(photo => photo.Photo)
                    .FirstOrDefault();
                if (profilePhoto != null)
                {
                    model.profilePicture = String.Format(
                        "data:image;base64,{0}",
                        Convert.ToBase64String(profilePhoto));
                }

                return model;
            }
        }

        public BasicInformationDTO GetBasicInfo(string userId)
        {
            BasicInformationDTO model = new BasicInformationDTO();
            try
            {
                using (CPRS_DatabaseContext db = new CPRS_DatabaseContext())
                {


                    var person = db.Person.SingleOrDefault(m => m.LoginId == userId);
                    if (person != null)
                    {
                        model.ApplicantName = person.Name;
                        model.FatherName = person.FatherName;
                        model.MotherName = person.MotherName;

                        if (person.Cnic != null)
                        {
                            model.CNIC = person.Cnic;
                        }
                        else
                        {
                            model.CNIC = person.PassportNumber;
                        }

                        if (person.Dob != null)
                            model.DOB = person.Dob;
                        model.Email = person.Email;
                        model.NationalityID = person.Nationality;
                        model.PhoneNumber = person.PhoneNumber;
                        if (person.Religion != null)
                            model.ReligionID = (short)person.Religion;
                        if (person.GenderId != null)
                            model.GenderID = (short)person.GenderId;
                        if (person.IsPakistani != null)
                            model.IsPakistani = (bool)person.IsPakistani;
                        if (person.IsDone != null)
                            model.IsDone = (bool)person.IsDone;

                    }

                    return model;

                }
            }
            catch
            {
                return model;
            }
        }
        public MailingInformationDTO GetMailingInfo(string userId)
        {
            using (CPRS_DatabaseContext db = new CPRS_DatabaseContext())
            {
                var address = db.Person
                    .AsNoTracking()
                    .Where(person => person.LoginId == userId)
                    .OrderBy(person => person.Id)
                    .Select(person => new
                    {
                        Address = person.MailingAddress.Address1,
                        CityId = person.MailingAddress.CityId,
                        DistrictId = person.MailingAddress.DistrictId,
                        RegionId = person.MailingAddress.RegionId,
                        CountryId = person.MailingAddress.CountryId,
                        IsDone = person.MailingAddress.IsDone
                    })
                .FirstOrDefault();

                if (address == null)
                {
                    return new MailingInformationDTO();
                }

                return new MailingInformationDTO
                {
                    Address = address.Address,
                    CityID = address.CityId.HasValue ? (int)address.CityId.Value : 0,
                    DistrictID = address.DistrictId ?? 0,
                    ProvinceID = address.RegionId.HasValue ? (int)address.RegionId.Value : 0,
                    CountryID = address.CountryId ?? 0,
                    IsDone = address.IsDone == true
                };
            }
        }

        public DomicileInformationDTO GetDomicileInfo(string userId)
        {
            using (CPRS_DatabaseContext db = new CPRS_DatabaseContext())
            {
                var address = db.Person
                    .AsNoTracking()
                    .Where(person => person.LoginId == userId)
                    .OrderBy(person => person.Id)
                    .Select(person => new
                    {
                        Address = person.DomicileDetail.Address1,
                        CityId = person.DomicileDetail.CityId,
                        DistrictId = person.DomicileDetail.DistrictId,
                        RegionId = person.DomicileDetail.RegionId,
                        CountryId = person.DomicileDetail.CountryId,
                        IsDone = person.DomicileDetail.IsDone
                    })
                .FirstOrDefault();

                if (address == null)
                {
                    return new DomicileInformationDTO();
                }

                return new DomicileInformationDTO
                {
                    PermanentAddress = address.Address,
                    CityID = address.CityId.HasValue ? (int)address.CityId.Value : 0,
                    DistrictID = address.DistrictId ?? 0,
                    DomicileProvinceID = address.RegionId.HasValue ? (int)address.RegionId.Value : 0,
                    CountryID = address.CountryId ?? 0,
                    IsDone = address.IsDone == true
                };
            }
        }
        public DocUploadDTO GetUploadDocument(string userId)
        {
            using (CPRS_DatabaseContext db = new CPRS_DatabaseContext())
            {
                var documents = db.PersonDocument
                    .AsNoTracking()
                    .Where(m => m.Person.LoginId == userId && m.Status == (short)StatusEnum.Active)
                    .OrderByDescending(m => m.EntryDate)
                    .ThenByDescending(m => m.Id)
                    .Select(m => new { m.CnicFront, m.CnicBack, m.IsDone })
                    .FirstOrDefault();
                var photo = db.PersonPhoto
                    .AsNoTracking()
                    .Where(m => m.Person.LoginId == userId && m.Status == (short)StatusEnum.Active)
                    .OrderByDescending(m => m.EntryDate)
                    .ThenByDescending(m => m.Id)
                    .Select(m => m.Photo)
                    .FirstOrDefault();

                var model = new DocUploadDTO();
                if (documents != null)
                {
                    if (documents.CnicFront != null)
                        model.CNICFrontSide = ImageDataUrl(documents.CnicFront);
                    if (documents.CnicBack != null)
                        model.CNICBackSide = ImageDataUrl(documents.CnicBack);
                    model.IsDone = documents.IsDone == true;
                }

                if (photo != null)
                    model.ProfilePhoto = ImageDataUrl(photo);

                return model;
            }
        }


        public ReviewApplicationDTO GetReviewBasicInfo(string userId)
        {
            using (CPRS_DatabaseContext db = new CPRS_DatabaseContext())
            {
                var person = db.Person
                    .AsNoTracking()
                    .Where(m => m.LoginId == userId)
                    .OrderBy(m => m.Id)
                    .Select(m => new
                    {
                        m.Name,
                        m.FatherName,
                        m.MotherName,
                        m.Cnic,
                        m.PassportNumber,
                        m.Dob,
                        m.Email,
                        m.Nationality,
                        m.PhoneNumber,
                        m.Religion,
                        m.GenderId,
                        m.IsPakistani
                    })
                .FirstOrDefault();
                if (person == null)
                {
                    return new ReviewApplicationDTO();
                }

                return new ReviewApplicationDTO
                {
                    ApplicantName = person.Name?.Trim(),
                    FatherName = person.FatherName?.Trim(),
                    MotherName = person.MotherName?.Trim(),
                    CNIC = (person.Cnic ?? person.PassportNumber)?.Trim(),
                    DOB = person.Dob.ToString("dd/MMM/yyyy"),
                    Email = person.Email?.Trim(),
                    Nationality = person.Nationality?.Trim(),
                    PhoneNumber = person.PhoneNumber?.Trim(),
                    Religion = person.Religion.HasValue
                        ? ((ReligionEnum)person.Religion.Value).ToString()
                        : null,
                    Gender = person.GenderId.HasValue
                        ? ((GenderEnum)person.GenderId.Value).ToString()
                        : null,
                    IsPakistani = person.IsPakistani.GetValueOrDefault()
                };
            }
        }

        public ReviewApplicationDTO GetReviewMailingInfo(string userId)
        {
            using (CPRS_DatabaseContext db = new CPRS_DatabaseContext())
            {
                var address = db.Person
                    .AsNoTracking()
                    .Where(person => person.LoginId == userId)
                    .OrderBy(person => person.Id)
                    .Select(person => new
                    {
                        Address = person.MailingAddress.Address1,
                        City = person.MailingAddress.City.Name,
                        District = person.MailingAddress.District.Name,
                        Province = person.MailingAddress.Region.Name,
                        Country = person.MailingAddress.Country.Name
                    })
                .FirstOrDefault();

                if (address == null)
                {
                    return new ReviewApplicationDTO();
                }

                return new ReviewApplicationDTO
                {
                    Address = address.Address?.Trim(),
                    City = address.City?.Trim(),
                    District = address.District?.Trim(),
                    Province = address.Province?.Trim(),
                    Country = address.Country?.Trim()
                };
            }
        }

        public ReviewApplicationDTO GetReviewDomicileInfo(string userId)
        {
            using (CPRS_DatabaseContext db = new CPRS_DatabaseContext())
            {
                var address = db.Person
                    .AsNoTracking()
                    .Where(person => person.LoginId == userId)
                    .OrderBy(person => person.Id)
                    .Select(person => new
                    {
                        Address = person.DomicileDetail.Address1,
                        City = person.DomicileDetail.City.Name,
                        District = person.DomicileDetail.District.Name,
                        Province = person.DomicileDetail.Region.Name,
                        Country = person.DomicileDetail.Country.Name
                    })
                .FirstOrDefault();

                if (address == null)
                {
                    return new ReviewApplicationDTO();
                }

                return new ReviewApplicationDTO
                {
                    PermanentAddress = address.Address?.Trim(),
                    DomicileCity = address.City?.Trim(),
                    DomicileDistrict = address.District?.Trim(),
                    DomicileProvince = address.Province?.Trim(),
                    DomicileCountry = address.Country?.Trim()
                };
            }
        }

        public ReviewApplicationDTO GetReviewUploadDocument(string userId)
        {
            using (CPRS_DatabaseContext db = new CPRS_DatabaseContext())
            {
                var documents = db.PersonDocument
                    .AsNoTracking()
                    .Where(m => m.Person.LoginId == userId && m.Status == (short)StatusEnum.Active)
                    .OrderByDescending(m => m.EntryDate)
                    .ThenByDescending(m => m.Id)
                    .Select(m => new { m.CnicFront, m.CnicBack })
                    .FirstOrDefault();
                var photo = db.PersonPhoto
                    .AsNoTracking()
                    .Where(m => m.Person.LoginId == userId && m.Status == (short)StatusEnum.Active)
                    .OrderByDescending(m => m.EntryDate)
                    .ThenByDescending(m => m.Id)
                    .Select(m => m.Photo)
                    .FirstOrDefault();

                var model = new ReviewApplicationDTO();
                if (documents != null)
                {
                    if (documents.CnicFront != null && documents.CnicFront.Length != 0)
                    {
                        model.CNICFrontSide = String.Format("data:image;base64,{0}", Convert.ToBase64String(documents.CnicFront));
                    }
                    if (documents.CnicBack != null && documents.CnicBack.Length != 0)
                    {
                        model.CNICBackSide = String.Format("data:image;base64,{0}", Convert.ToBase64String(documents.CnicBack));
                    }
                }

                if (photo != null && photo.Length != 0)
                {
                    model.ProfilePhoto = String.Format("data:image;base64,{0}", Convert.ToBase64String(photo));
                }

                return model;
            }
        }

        private static (int StatusCode, JsonReturnDTO Response) Success(string message) =>
            (StatusCodes.Status200OK, new JsonReturnDTO
            {
                icon = JsonIconEnum.success.ToString(),
                message = message,
                title = JsonIconEnum.success.ToString()
            });

        private static (int StatusCode, JsonReturnDTO Response) Failure(int statusCode, string message) =>
            (statusCode, new JsonReturnDTO
            {
                icon = JsonIconEnum.error.ToString(),
                message = message,
                title = "Error"
            });
    }
}