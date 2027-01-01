using DTO.Qualification;
using System;
using System.Collections.Generic;
using System.Text;
using CPRS_Data_Access_Layer.Models;
using System.Linq;
using CPRS_Business_Logic.ApiInfrastructure;
using CPRS_Business_Logic.ApiInfrastructure.Client;
using ReturnCodes;
using DTO.Primitives;
using DTO.JsonModel;
using System.IO;
using DTO.Membership;
using CPRS_Computing_Professional_Registration_System.DTOs.Applications.ComputingGraduate;
using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using System.Data;
using CPRS_Computing_Professional_Registration_System.Interfaces.Applications.ComputingGraduate;
using CPRS_Business_Logic.Applications.Common;

namespace CPRS_Computing_Professional_Registration_System.BusinessLogic.Applications.ComputingGraduate
{
    public class QualificationBL : IQualificationBL
    {
        private readonly AASClient _aasClient;
        private readonly IDbContextFactory<CPRS_DatabaseContext> _dbContextFactory;
        private readonly bool _aasEnabled;

        public QualificationBL(
            AASClient aasClient,
            IDbContextFactory<CPRS_DatabaseContext> dbContextFactory,
            IConfiguration configuration)
        {
            _aasClient = aasClient;
            _dbContextFactory = dbContextFactory;
            _aasEnabled = configuration.GetValue<bool>("AAS:Enabled");
        }

        public async Task<bool> HasExistingCgApplicationAsync(string userId, CancellationToken cancellationToken)
        {
            await using var db = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
            return await db.MembershipApplication
                .AsNoTracking()
                .AnyAsync(application => application.Person.LoginId == userId &&
                    application.MembershipCatId == (short)MembershipCategoryEnum.Computing_Graduate,
                    cancellationToken);
        }

        public async Task<string> GetCgApplicationCardStateAsync(string userId, CancellationToken cancellationToken)
        {
            await using var db = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
            var application = await db.MembershipApplication
                .AsNoTracking()
                .Where(candidate => candidate.Person.LoginId == userId &&
                    candidate.MembershipCatId == (short)MembershipCategoryEnum.Computing_Graduate)
                .OrderByDescending(candidate => candidate.CreatedDate)
                .ThenByDescending(candidate => candidate.Id)
                .Select(candidate => new { candidate.Id, candidate.Status, candidate.Islocked })
                .FirstOrDefaultAsync(cancellationToken);

            if (application is null)
                return "notApplied";

            if (CgRejectedApplication.GetLatestRejectedApplicationId(db, userId).HasValue)
                return "rejected";

            var hasRejectedOrCancelledLatestChange = await db.MemChangeSet
                .AsNoTracking()
                .AnyAsync(change => change.ApplicationId == application.Id &&
                    change.IsLatest == true &&
                    (change.Status == (short)StatusEnum.Rejected ||
                     change.Status == (short)StatusEnum.InActive),
                    cancellationToken);

            if (hasRejectedOrCancelledLatestChange)
                return "existing";
            if (application.Islocked == true || application.Status == (short)MemApplicationStatusEnum.Application_Submission)
                return "submitted";
            if (application.Status == (short)MemApplicationStatusEnum.Account_Activation ||
                application.Status == (short)MemApplicationStatusEnum.Email_Verification)
                return "started";

            return "existing";
        }

        public async Task<StringReturnDTO> ApplyForCG(
            string UserId,
            AddGraduationInfoDTO model,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(UserId))
                return new StringReturnDTO { IsError = true, message = "Sign in before applying." };

            if (model.InstituteID <= 0 || model.ProgramCategoryID <= 0 ||
                model.IntakeBatchYear < 1975 ||
                model.IntakeBatchSession is not (int)SessionEnum.Spring and not (int)SessionEnum.Fall)
            {
                return new StringReturnDTO { IsError = true, message = "Choose valid graduate application details." };
            }
            var minimumCompletionYear = model.IntakeBatchYear + 4;
            if (model.CompletionYear < minimumCompletionYear)
            {
                return new StringReturnDTO
                {
                    IsError = true,
                    message = $"Completion year must be at least {minimumCompletionYear - model.IntakeBatchYear} years after the batch year ({minimumCompletionYear} or later)."
                };
            }
            if (model.CompletionYear > DateTime.Now.Year)
            {
                return new StringReturnDTO
                {
                    IsError = true,
                    message = $"Completion year cannot be later than {DateTime.Now.Year}."
                };
            }

            await using var db = await _dbContextFactory.CreateDbContextAsync(cancellationToken);
            var person = await db.Person.SingleOrDefaultAsync(
                candidate => candidate.LoginId == UserId,
                cancellationToken);
            if (person is null)
                return new StringReturnDTO { IsError = true, message = "Your signed-in profile could not be found." };

            if (await db.MembershipApplication.AnyAsync(
                    application => application.PersonId == person.Id,
                    cancellationToken))
            {
                return new StringReturnDTO { IsError = true, message = "Membership already Exist" };
            }

            var hasCnic = !string.IsNullOrWhiteSpace(person.Cnic);
            var hasPassport = !string.IsNullOrWhiteSpace(person.PassportNumber);
            if (!hasCnic && !hasPassport)
            {
                return new StringReturnDTO
                {
                    IsError = true,
                    message = "Add a CNIC or passport to your profile before applying."
                };
            }

            var institute = await db.Institute
                .AsNoTracking()
                .Where(candidate => candidate.Id == model.InstituteID)
                .Select(candidate => new
                {
                    candidate.IsAffiliated,
                    candidate.DegreeAwardingInstituteId,
                    candidate.Aasid
                })
                .SingleOrDefaultAsync(cancellationToken);
            var isValidProgram = await db.ProgramCategory.AnyAsync(
                program => program.Id == model.ProgramCategoryID &&
                           program.Status == (short)StatusEnum.Active &&
                           program.ProgramLevelId == 1,
                cancellationToken);
            if (institute is null || !isValidProgram)
            {
                return new StringReturnDTO { IsError = true, message = "Choose a valid university and program." };
            }
            var accredited = false;
            var hecAttestedDegree = true;
            AASStudentVerificationResponseDTO? aasResponse = null;
            if (_aasEnabled)
            {
                if (institute.Aasid == null)
                {
                    return new StringReturnDTO { IsError = true, message = "This university is not linked with AAS." };
                }
                var query = new AASStudentVerificationQueryDTO
                {
                    IsWithCNIC = hasCnic,
                    CNIC = hasCnic ? person.Cnic : null,
                    Passport = hasCnic ? null : person.PassportNumber,
                    ProgramCategoryID = model.ProgramCategoryID,
                    InstID = Convert.ToInt32(institute.Aasid),
                    BYear = model.IntakeBatchYear,
                    BSession = model.IntakeBatchSession
                };
                aasResponse = await _aasClient.AccreditStatusForCGAsync(query, cancellationToken);
                if (aasResponse.Code == 0)
                {
                    return new StringReturnDTO
                    {
                        IsError = true,
                        message = "We could not verify your details. Please check your university, program, batch and session."
                    };
                }
                if (!aasResponse.IsAccreditedBatch)
                {
                    return new StringReturnDTO
                    {
                        IsError = true,
                        message = "This batch is not accredited by NCEAC and is not eligible."
                    };
                }

                accredited = aasResponse.IsAccreditedBatch;
                hecAttestedDegree = accredited && !aasResponse.IsDataAvailable;
            }
            await using var transaction = await db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);
            try
            {
                if (await db.MembershipApplication.AnyAsync(
                        application => application.PersonId == person.Id,
                        cancellationToken))
                {
                    return new StringReturnDTO { IsError = true, message = "Membership already Exist" };
                }

                var qualification = await db.Qualification.SingleOrDefaultAsync(
                    item => item.PersonId == person.Id,
                    cancellationToken);
                if (qualification is null)
                {
                    qualification = new Qualification
                    {
                        PersonId = person.Id,
                        Status = (short)StatusEnum.Active
                    };
                    db.Qualification.Add(qualification);
                }

                var graduate = await db.GraduateQualification.SingleOrDefaultAsync(
                    item => item.QualificationId == qualification.Id,
                    cancellationToken);
                if (graduate is null)
                {
                    graduate = new GraduateQualification
                    {
                        Qualification = qualification,
                        InstituteId = model.InstituteID,
                        ProgramCatId = model.ProgramCategoryID,
                        IntakeBatchYear = model.IntakeBatchYear,
                        IntakeBatchSession = (short)model.IntakeBatchSession,
                        CompletionYear = model.CompletionYear,
                        IsAffiliated = institute.IsAffiliated,
                        DegreeAwardingId = institute.IsAffiliated ? institute.DegreeAwardingInstituteId : null,
                        Status = (short)StatusEnum.Pending,
                        IsLocked = false
                    };
                    db.GraduateQualification.Add(graduate);
                }

                graduate.IsAccreditated = accredited;
                graduate.HecAttestedDegree = hecAttestedDegree;

                var membership = new MembershipApplication
                {
                    PersonId = person.Id,
                    MembershipCatId = (short)MembershipCategoryEnum.Computing_Graduate,
                    CreatedDate = DateTime.Now,
                    RegStudId = aasResponse is { RegStdId: > 0 } ? aasResponse.RegStdId : null,
                    AccreditatedInstitute = accredited,
                    Status = (short)MemApplicationStatusEnum.Email_Verification
                };
                db.MembershipApplication.Add(membership);
                await db.SaveChangesAsync(cancellationToken);

                var emailVerificationStatus = await db.MembershipStatusLevel
                    .Where(status => status.MembershipCatId == (int)MembershipCategoryEnum.Computing_Graduate &&
                                     status.StatusNavigation.EnumId == (int)MemApplicationStatusEnum.Email_Verification)
                    .OrderBy(status => status.Id)
                    .FirstOrDefaultAsync(cancellationToken);
                if (emailVerificationStatus is null)
                {
                    throw new InvalidOperationException(
                        "The Computing Graduate email-verification status is not configured.");
                }

                var userRole = await db.UsersRoles.FirstOrDefaultAsync(
                    role => role.UserId == UserId,
                    cancellationToken);
                var applyingRole = await db.Roles.FirstOrDefaultAsync(
                    role => role.Name == UserRoleTypeEnum.Appylying_CG.ToString(),
                    cancellationToken);
                if (userRole is null || applyingRole is null)
                {
                    throw new InvalidOperationException("The required Computing Graduate user role is not configured.");
                }

                db.MemChangeSet.Add(new MemChangeSet
                {
                    ApplicationId = membership.Id,
                    MemStatusId = emailVerificationStatus.Id,
                    Status = (short)StatusEnum.Active,
                    EntryDate = DateTime.Now,
                    IsLatest = true
                });
                db.UsersRoles.Remove(userRole);
                db.UsersRoles.Add(new UsersRoles
                {
                    UserId = UserId,
                    RoleId = applyingRole.Id
                });
                await db.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return new StringReturnDTO { IsError = false, message = "Membership has been created" };
            }
            catch
            {
                await transaction.RollbackAsync(CancellationToken.None);
                throw;
            }
        }
        public JsonReturnDTO SaveMatricInfo(string UserId, SaveMatricInfoDTO model)
        {
            return SaveSecondaryEducation(
                UserId,
                10,
                model.BoardNameID,
                model.CertificateID,
                model.BatchYearID,
                model.PassingYearID,
                model.Totalmarks,
                model.ObtainedMarks,
                model.MarksheetFile,
                model.MarksheetContentType,
                model.CertificateFile,
                model.CertificateContentType);
        }

        public JsonReturnDTO SaveInterInfor(string UserId, SaveInterInfoDTO model)
        {
            return SaveSecondaryEducation(
                UserId,
                12,
                model.BoardNameID,
                model.CertificateID,
                model.BatchYearID,
                model.PassingYearID,
                model.Totalmarks,
                model.ObtainedMarks,
                model.MarksheetFile,
                model.MarksheetContentType,
                model.CertificateFile,
                model.CertificateContentType);
        }
        public JsonReturnDTO SaveGraduateInfo(string userId, SaveGraduationInfoDTO model)
        {
            JsonReturnDTO Error(string message) => new()
            {
                icon = JsonIconEnum.error.ToString(),
                message = message,
                title = "Error"
            };

            if (string.IsNullOrWhiteSpace(userId))
                return Error("Sign in before saving graduate information.");
            if (model.TotalCGPA <= 0 || model.ObtainedCGPA < 0 || model.ObtainedCGPA > model.TotalCGPA)
                return Error("Enter valid obtained and total CGPA values.");
            if (model.IsAttested && string.IsNullOrWhiteSpace(model.TicketNumber))
                return Error("HEC ticket number is required when the degree is HEC-attested.");
            if (model.IsAffiliated && model.DegreeAwardingInstituteID is null or <= 0)
                return Error("Choose a degree-awarding institute for an affiliated university.");
            if (!IsValidGraduateImage(model.Transcript1, model.Transcript1ContentType) ||
                !IsValidGraduateImage(model.Transcript2, model.Transcript2ContentType) ||
                !IsValidGraduateImage(model.Degree, model.DegreeContentType))
            {
                return Error("Files must be JPG or PNG images and 500 KB or smaller.");
            }

            using var db = new CPRS_DatabaseContext();
            using var transaction = db.Database.BeginTransaction(IsolationLevel.Serializable);
            var isRejectedCgApplication = CgRejectedApplication.GetLatestRejectedApplicationId(db, userId).HasValue;
            var qualification = db.Qualification
                .Where(item => item.Person.LoginId == userId)
                .OrderByDescending(item => item.Id)
                .FirstOrDefault();
            if (qualification is null)
                return Error("Your Computing Graduate application could not be found.");

            var graduate = db.GraduateQualification
                .Where(item => item.QualificationId == qualification.Id &&
                    item.ProgramCat.ProgramLevelId == 1 &&
                    item.Status != (short)StatusEnum.InActive)
                .OrderByDescending(item => item.Id)
                .FirstOrDefault();
            if (graduate is null)
                return Error("Your saved graduate application could not be found.");
            if (graduate.IsLocked && !isRejectedCgApplication)
                return Error("Your graduate qualification is locked and cannot be changed.");

            if (model.IsAffiliated)
            {
                var validDegreeAwardingInstitute = db.DegreeAwardingInstitute.Any(item =>
                    item.Id == model.DegreeAwardingInstituteID &&
                    item.Status == (short)StatusEnum.Active);
                if (!validDegreeAwardingInstitute)
                    return Error("Choose a valid active degree-awarding institute.");
            }

            var document = db.GraduateDocument
                .Where(item => item.GraduateId == graduate.Id)
                .OrderByDescending(item => item.EntryDate)
                .ThenByDescending(item => item.Id)
                .FirstOrDefault();
            var transcript = model.Transcript1 ?? document?.Transcript1;
            var degree = model.Degree ?? document?.Degree;
            if (transcript is null || degree is null)
                return Error("Upload both the transcript and degree before continuing.");

            graduate.ObtainedCgpa = model.ObtainedCGPA;
            graduate.TotalCgpa = model.TotalCGPA;
            graduate.HecAttestedDegree = model.IsAttested;
            if (model.IsAttested && !string.IsNullOrWhiteSpace(model.TicketNumber))
                graduate.HecticketNumber = model.TicketNumber.Trim();
            graduate.IsAffiliated = model.IsAffiliated;
            graduate.DegreeAwardingId = model.IsAffiliated ? model.DegreeAwardingInstituteID : null;
            graduate.IsDone = true;

            if (document is null)
            {
                document = new GraduateDocument
                {
                    GraduateId = graduate.Id,
                    Transcript1 = transcript,
                    Degree = degree,
                    Transcript2 = model.Transcript2,
                    EntryDate = DateTime.Now,
                    Status = (short)StatusEnum.Active
                };
                db.GraduateDocument.Add(document);
            }
            else
            {
                document.Transcript1 = transcript;
                document.Degree = degree;
                if (model.Transcript2 is not null)
                    document.Transcript2 = model.Transcript2;
                document.EntryDate = DateTime.Now;
                document.Status = (short)StatusEnum.Active;
            }

            db.SaveChanges();
            transaction.Commit();
            return new JsonReturnDTO
            {
                icon = JsonIconEnum.success.ToString(),
                message = "Graduate information has been saved successfully.",
                title = "Success"
            };
        }

        private static bool IsValidGraduateImage(byte[]? file, string? contentType)
        {
            if (file is null)
                return true;
            if (file.Length == 0 || file.Length > 500 * 1024)
                return false;

            var isJpeg = file.Length >= 3 && file[0] == 0xFF && file[1] == 0xD8 && file[2] == 0xFF;
            var isPng = file.Length >= 8 && file.Take(8).SequenceEqual(
                new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A });
            return (isJpeg && string.Equals(contentType, "image/jpeg", StringComparison.OrdinalIgnoreCase)) ||
                (isPng && string.Equals(contentType, "image/png", StringComparison.OrdinalIgnoreCase));
        }

        private static string? ToGraduateImageDataUrl(byte[]? file)
        {
            if (file is null)
                return null;

            var contentType = file.Length >= 3 && file[0] == 0xFF && file[1] == 0xD8 && file[2] == 0xFF
                ? "image/jpeg"
                : file.Length >= 8 && file.Take(8).SequenceEqual(
                    new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A })
                    ? "image/png"
                    : null;
            return contentType is null ? null : $"data:{contentType};base64,{Convert.ToBase64String(file)}";
        }

        // Save Employment Information 


        //public JsonReturnDTO SaveEmploymentInfo(string UserId, EmploymentDTO model)
        //{



        //    using (CPRS_DatabaseContext db = new CPRS_DatabaseContext())
        //    {


        //        using (var trans = db.Database.BeginTransaction())
        //        {

        //            try
        //            {
        //                var person = db.Person.SingleOrDefault(m => m.LoginId == UserId);
        //                if (person != null)
        //                {
        //                    if (person.Islocked == true)
        //                    {
        //                        return new JsonReturnDTO { icon = JsonIconEnum.error.ToString(), message = "your Personnal information is locked", title = "Error" };
        //                    }

        //                    JobExperience experience;
        //                    if (person.JobExperience.Count == 0 || person.JobExperience == null)
        //                    {
        //                        experience = new JobExperience();
        //                        if (model.IsEmployed)
        //                        {

        //                            if (model.CompanyId !=0 && model.Experience!=0 && model.MaxSalary!=0 && model.MinSalary!=0 && model.ContactNo!=null  && model.Designation!=null && model.EmploymentTypeId!=0 && model.joiningDate!=null )
        //                            {
        //                                experience.CompanyId = model.CompanyId;
        //                                experience.OtherCompanyName = model.OtherCompanyName;
        //                                experience.Designation = model.Designation;
        //                                experience.ContactNo = model.ContactNo;


        //                                experience.StartDate = Convert.ToDateTime(model.joiningDate);
        //                                experience.Enddate = Convert.ToDateTime(model.leavingDate);
        //                                experience.PersonId = person.Id;
        //                                experience.Status = (short)StatusEnum.Active;



        //                                experience.MaxSalary = model.MaxSalary;
        //                                experience.MinSalary = model.MinSalary;
        //                                experience.ExperienceInYear = model.Experience;
        //                                experience.ContractTypeId = model.EmploymentTypeId;
        //                            }
        //                            else
        //                            {
        //                                return new JsonReturnDTO { icon = JsonIconEnum.error.ToString(), message = "Plz fill complete information", title = "Error" };

        //                            }






        //                        }
        //                        else
        //                        {


        //                            if (model.FYPProjectName == null)
        //                            {
        //                                return new JsonReturnDTO { icon = JsonIconEnum.error.ToString(), message = "FYP Field Not Empty", title = "Error" };
        //                            }

        //                            experience.FYPName = model.FYPProjectName;


        //                            experience.CompanyId = 26;

        //                            experience.Designation = "UnEmployed";


        //                            experience.PersonId = person.Id;



        //                            //    experience.IsLocked = true;
        //                            experience.Status = (short)StatusEnum.Active;
        //                        }
        //                        db.JobExperience.Add(experience);


        //                    }

        //                    else
        //                    {



        //                        var experienceData = person.JobExperience.Where(x => x.Status == (short)StatusEnum.Active).FirstOrDefault();


        //                        if(experienceData != null)
        //                        { 

        //                       if (model.IsEmployed)
        //                        {

        //                                if (model.CompanyId != 0 && model.Experience != 0 && model.MaxSalary != 0 && model.MinSalary != 0 && model.ContactNo != null && model.Designation != null && model.EmploymentTypeId != 0 && model.joiningDate != null)
        //                                {

        //                                    experienceData.Status = (short)StatusEnum.InActive;
        //                                    db.Entry(experienceData).State = EntityState.Modified;



        //                                    JobExperience jobExp = new JobExperience();




        //                                    jobExp.CompanyId = model.CompanyId;
        //                                    jobExp.OtherCompanyName = model.OtherCompanyName;
        //                                    jobExp.Designation = model.Designation;
        //                                    jobExp.ContactNo = model.ContactNo;


        //                                    jobExp.StartDate = Convert.ToDateTime(model.joiningDate);
        //                                    jobExp.Enddate = Convert.ToDateTime(model.leavingDate);
        //                                    jobExp.PersonId = person.Id;
        //                                    jobExp.Status = (short)StatusEnum.Active;


        //                                    jobExp.MaxSalary = model.MaxSalary;
        //                                    jobExp.MinSalary = model.MinSalary;
        //                                    jobExp.ExperienceInYear = model.Experience;
        //                                    jobExp.ContractTypeId = model.EmploymentTypeId;



        //                                    db.JobExperience.Add(jobExp);
        //                                }
        //                                else
        //                                {
        //                                    return new JsonReturnDTO { icon = JsonIconEnum.error.ToString(), message = "Plz fill complete information", title = "Error" };

        //                                }


        //                            }
        //                        else
        //                        {


        //                            if (model.FYPProjectName == null)
        //                            {
        //                                return new JsonReturnDTO { icon = JsonIconEnum.error.ToString(), message = "FYP Field Not Empty", title = "Error" };
        //                            }

        //                            experienceData.Status= (short)StatusEnum.InActive;
        //                            db.Entry(experienceData).State = EntityState.Modified;

        //                            JobExperience jobExperience = new JobExperience();

        //                            jobExperience.CompanyId = 26;
        //                            jobExperience.PersonId = person.Id;
        //                            jobExperience.Status = (short)StatusEnum.Active;
        //                            jobExperience.FYPName=model.FYPProjectName;
        //                            jobExperience.Designation = "UnEmployed";

        //                            db.JobExperience.Add(jobExperience);









        //                            // Update Error  Company Not enter 0
        //                            //experienceData.CompanyId = 2;
        //                            //experienceData.OtherCompanyName = null;
        //                            //experienceData.Designation = null;
        //                            //experienceData.ContactNo = null;


        //                            //experienceData.StartDate = null;
        //                            //experienceData.Enddate = null;
        //                            //experienceData.PersonId = person.Id;

        //                            //experienceData.MaxSalary = null;
        //                            //experienceData.MinSalary = null;
        //                            //experienceData.ExperienceInYear = 0;
        //                            //experienceData.ContractTypeId = null;


        //                            //experienceData.Status = (short)StatusEnum.Active;
        //                        }


        //                        }



        //                    }

        //                    db.SaveChanges();
        //                    trans.Commit();
        //                    return new JsonReturnDTO { icon = JsonIconEnum.success.ToString(), message = "Your data has been saved successfully", title = JsonIconEnum.success.ToString() };
        //                }



        //                else
        //                {
        //                    return new JsonReturnDTO { icon = JsonIconEnum.error.ToString(), message = "Unable to save the data.", title = "Error" };
        //                }
        //            }





        //            catch (Exception e)
        //            {
        //                return new JsonReturnDTO { icon = JsonIconEnum.error.ToString(), message = "Unable to save the data.", title = "Error" };
        //            }


        //        }
        //    }






        //}



        public JsonReturnDTO SaveEmploymentInfo(string UserId, EmploymentDTO model)
        {



            using (CPRS_DatabaseContext db = new CPRS_DatabaseContext())
            {


                using (var trans = db.Database.BeginTransaction(IsolationLevel.Serializable))
                {

                    try
                    {
                        var isRejectedCgApplication = CgRejectedApplication.GetLatestRejectedApplicationId(db, UserId).HasValue;
                        var person = db.Person.SingleOrDefault(m => m.LoginId == UserId);
                        if (person != null)
                        {
                            if (person.Islocked == true && !isRejectedCgApplication)
                            {
                                return new JsonReturnDTO { icon = JsonIconEnum.error.ToString(), message = "your Personnal information is locked", title = "Error" };
                            }

                            JobExperience experience;
                            var activeExperiences = db.JobExperience
                                .Where(x => x.PersonId == person.Id && x.Status == (short)StatusEnum.Active)
                                .ToList();
                            var activeExperience = activeExperiences.OrderByDescending(experience => experience.Id).FirstOrDefault();
                            if (model.IsEmployed is null)
                            {
                                return new JsonReturnDTO { icon = JsonIconEnum.error.ToString(), message = "Choose whether you are currently employed.", title = "Error" };
                            }
                            if (!isRejectedCgApplication && activeExperiences.Any(experience => experience.IsLocked == true))
                            {
                                return new JsonReturnDTO { icon = JsonIconEnum.error.ToString(), message = "Your employment information is locked and cannot be changed.", title = "Error" };
                            }
                            if (model.IsEmployed == true)
                            {
                                if (model.CompanyId <= 0 || model.Experience <= 0 || double.IsNaN(model.Experience) || double.IsInfinity(model.Experience) ||
                                    model.MaxSalary <= 0 || model.MinSalary <= 0 || model.MinSalary > model.MaxSalary ||
                                    string.IsNullOrWhiteSpace(model.Designation) || string.IsNullOrWhiteSpace(model.ContactNo) ||
                                    model.EmploymentTypeId < 1 || model.EmploymentTypeId > 3 || model.joiningDate is null ||
                                    (model.leavingDate is not null && model.leavingDate < model.joiningDate))
                                {
                                    return new JsonReturnDTO { icon = JsonIconEnum.error.ToString(), message = "Complete all required employment fields with valid values.", title = "Error" };
                                }
                                if (model.CompanyId == 1000)
                                {
                                    if (string.IsNullOrWhiteSpace(model.OtherCompanyName))
                                        return new JsonReturnDTO { icon = JsonIconEnum.error.ToString(), message = "Enter the other employer name.", title = "Error" };
                                }
                                else if (!db.CompanyName.Any(company => company.Id == model.CompanyId && company.Status == (short)StatusEnum.Active))
                                {
                                    return new JsonReturnDTO { icon = JsonIconEnum.error.ToString(), message = "Choose an active employer from the list.", title = "Error" };
                                }
                            }
                            else if (string.IsNullOrWhiteSpace(model.FYPProjectName))
                            {
                                return new JsonReturnDTO { icon = JsonIconEnum.error.ToString(), message = "Enter your final year project title.", title = "Error" };
                            }

                            var isUnchanged = activeExperiences.Count == 1 && activeExperience is not null &&
                                (model.IsEmployed == true
                                    ? activeExperience.FYPName is null &&
                                        activeExperience.CompanyId == (model.CompanyId == 1000 ? (int?)null : model.CompanyId) &&
                                        string.Equals(activeExperience.OtherCompanyName, model.CompanyId == 1000 ? model.OtherCompanyName : null, StringComparison.Ordinal) &&
                                        string.Equals(activeExperience.Designation, model.Designation, StringComparison.Ordinal) &&
                                        string.Equals(activeExperience.ContactNo, model.ContactNo, StringComparison.Ordinal) &&
                                        activeExperience.MinSalary == model.MinSalary &&
                                        activeExperience.MaxSalary == model.MaxSalary &&
                                        activeExperience.ExperienceInYear == model.Experience &&
                                        activeExperience.ContractTypeId == model.EmploymentTypeId &&
                                        activeExperience.StartDate?.Date == model.joiningDate?.Date &&
                                        activeExperience.Enddate?.Date == model.leavingDate?.Date
                                    : activeExperience.FYPName is not null &&
                                        string.Equals(activeExperience.FYPName, model.FYPProjectName!.Trim(), StringComparison.Ordinal));
                            if (isUnchanged)
                            {
                                trans.Commit();
                                return new JsonReturnDTO { icon = JsonIconEnum.success.ToString(), message = "Your data has been saved successfully", title = JsonIconEnum.success.ToString() };
                            }

                            foreach (var oldExperience in activeExperiences)
                            {
                                oldExperience.Status = (short)StatusEnum.InActive;
                            }

                            if (activeExperience == null)
                            {
                                experience = new JobExperience();
                                if ((bool)model.IsEmployed)
                                {

                                    if (model.CompanyId != null && model.Experience != 0 && model.MaxSalary != 0 && model.MinSalary != 0 && model.ContactNo != null && model.Designation != null && model.EmploymentTypeId != 0 && model.joiningDate != null)
                                    {


                                        if (model.CompanyId == 1000)
                                        {
                                            experience.CompanyId = null;
                                            experience.OtherCompanyName = model.OtherCompanyName;
                                        }
                                        else
                                        {
                                            experience.CompanyId = model.CompanyId;
                                            experience.OtherCompanyName = null;
                                        }
                                        //experience.CompanyId = model.CompanyId;
                                        experience.Designation = model.Designation;
                                        experience.ContactNo = model.ContactNo;


                                        //experience.StartDate = Convert.ToDateTime(model.joiningDate);
                                        //experience.Enddate = Convert.ToDateTime(model.leavingDate);
                                        experience.StartDate = model.joiningDate;
                                        experience.Enddate = model.leavingDate;
                                        experience.PersonId = person.Id;
                                        experience.Status = (short)StatusEnum.Active;



                                        experience.MaxSalary = model.MaxSalary;
                                        experience.MinSalary = model.MinSalary;
                                        experience.ExperienceInYear = model.Experience;
                                        experience.ContractTypeId = model.EmploymentTypeId;
                                    }
                                    else
                                    {
                                        return new JsonReturnDTO { icon = JsonIconEnum.error.ToString(), message = "Plz fill complete information", title = "Error" };

                                    }






                                }
                                else
                                {


                                    if (model.FYPProjectName == null)
                                    {
                                        return new JsonReturnDTO { icon = JsonIconEnum.error.ToString(), message = "FYP Field Not Empty", title = "Error" };
                                    }

                                    experience.FYPName = model.FYPProjectName.Trim();
                                    experience.Designation = "UnEmployed";


                                    experience.PersonId = person.Id;



                                    //    experience.IsLocked = true;
                                    experience.Status = (short)StatusEnum.Active;
                                }
                                db.JobExperience.Add(experience);


                            }

                            else
                            {



                                var experienceData = new JobExperience();


                                if (experienceData != null)
                                {

                                    if ((bool)model.IsEmployed)
                                    {

                                        if (model.CompanyId != null && model.Experience != 0 && model.MaxSalary != 0 && model.MinSalary != 0 && model.ContactNo != null && model.Designation != null && model.EmploymentTypeId != 0 && model.joiningDate != null)
                                        {

                                            experience = experienceData;

                                            if (model.CompanyId == 1000)
                                            {
                                                experience.CompanyId = null;
                                                experience.OtherCompanyName = model.OtherCompanyName;
                                            }
                                            else
                                            {
                                                experience.CompanyId = model.CompanyId;
                                                experience.OtherCompanyName = null;
                                            }

                                            //jobExp.CompanyId = model.CompanyId;


                                            experience.FYPName = null;
                                            experience.Designation = model.Designation;
                                            experience.ContactNo = model.ContactNo;


                                            //experience.StartDate = Convert.ToDateTime(model.joiningDate);
                                            //experience.Enddate = Convert.ToDateTime(model.leavingDate);
                                            experience.StartDate = model.joiningDate;
                                            experience.Enddate = model.leavingDate;
                                            experience.PersonId = person.Id;
                                            experience.Status = (short)StatusEnum.Active;


                                            experience.MaxSalary = model.MaxSalary;
                                            experience.MinSalary = model.MinSalary;
                                            experience.ExperienceInYear = model.Experience;
                                            experience.ContractTypeId = model.EmploymentTypeId;
                                        }
                                        else
                                        {
                                            return new JsonReturnDTO { icon = JsonIconEnum.error.ToString(), message = "Plz fill complete information", title = "Error" };

                                        }


                                    }
                                    else
                                    {


                                        if (model.FYPProjectName == null)
                                        {
                                            return new JsonReturnDTO { icon = JsonIconEnum.error.ToString(), message = "FYP Field Not Empty", title = "Error" };
                                        }

                                        JobExperience jobExperience = experienceData;

                                        jobExperience.CompanyId = null;
                                        jobExperience.PersonId = person.Id;
                                        jobExperience.Status = (short)StatusEnum.Active;
                                        jobExperience.FYPName = model.FYPProjectName.Trim();
                                        jobExperience.Designation = "UnEmployed";
                                        jobExperience.OtherCompanyName = null;
                                        jobExperience.ContactNo = null;
                                        jobExperience.StartDate = null;
                                        jobExperience.Enddate = null;
                                        jobExperience.MinSalary = null;
                                        jobExperience.MaxSalary = null;
                                        jobExperience.ExperienceInYear = null;
                                        jobExperience.ContractTypeId = null;









                                        // Update Error  Company Not enter 0
                                        //experienceData.CompanyId = 2;
                                        //experienceData.OtherCompanyName = null;
                                        //experienceData.Designation = null;
                                        //experienceData.ContactNo = null;


                                        //experienceData.StartDate = null;
                                        //experienceData.Enddate = null;
                                        //experienceData.PersonId = person.Id;

                                        //experienceData.MaxSalary = null;
                                        //experienceData.MinSalary = null;
                                        //experienceData.ExperienceInYear = 0;
                                        //experienceData.ContractTypeId = null;


                                        //experienceData.Status = (short)StatusEnum.Active;
                                    }
                                    db.JobExperience.Add(experienceData);

                                }



                            }

                            db.SaveChanges();
                            trans.Commit();
                            return new JsonReturnDTO { icon = JsonIconEnum.success.ToString(), message = "Your data has been saved successfully", title = JsonIconEnum.success.ToString() };
                        }



                        else
                        {
                            return new JsonReturnDTO { icon = JsonIconEnum.error.ToString(), message = "Unable to save the data.", title = "Error" };
                        }
                    }





                    catch (Exception e)
                    {
                        return new JsonReturnDTO { icon = JsonIconEnum.error.ToString(), message = "Unable to save the data.", title = "Error" };
                    }


                }
            }






        }




        // Save New Employment 
        //public JsonReturnDTO SaveNewEmployment(string UserId, AddNewEmpDTO model)
        //{



        //    using (CPRS_DatabaseContext db = new CPRS_DatabaseContext())
        //    {


        //        using (var trans = db.Database.BeginTransaction())
        //        {

        //            try
        //            {
        //                var person = db.Person.SingleOrDefault(m => m.LoginId == UserId);
        //                if (person != null)
        //                {
        //                    //if (person.Islocked == true)
        //                    //{
        //                    //    return new JsonReturnDTO { icon = JsonIconEnum.error.ToString(), message = "your Personnal information is locked", title = "Error" };
        //                    //}

        //                    JobExperience experience;
        //                    if (person.JobExperience.Count == 0 || person.JobExperience == null)
        //                    {
        //                        experience = new JobExperience();
        //                        if (model.EmpIsEmployed)
        //                        {



        //                            if ( model.EmpExperience != 0 && model.EmpMaxSalary != 0 && model.EmpMinSalary != 0 && model.EmpContactNo != null && model.EmpDesignation != null && model.EmpEmploymentTypeId != 0 && model.EmpjoiningDate != null)
        //                            {

        //                                if (model.EmpCompanyId == 1000)
        //                                {
        //                                    experience.CompanyId = null;
        //                                    experience.OtherCompanyName = model.EmpOtherCompanyName;
        //                                }
        //                                else
        //                                {
        //                                    experience.CompanyId = model.EmpCompanyId;
        //                                    experience.OtherCompanyName = null;
        //                                }

        //                                //experience.CompanyId = model.EmpCompanyId;
        //                                //experience.OtherCompanyName = model.EmpOtherCompanyName;
        //                                experience.Designation = model.EmpDesignation;
        //                                experience.ContactNo = model.EmpContactNo;


        //                                experience.StartDate = Convert.ToDateTime(model.EmpjoiningDate);
        //                                experience.Enddate = null;
        //                                experience.PersonId = person.Id;
        //                                experience.Status = (short)StatusEnum.Active;



        //                                experience.MaxSalary = model.EmpMaxSalary;
        //                                experience.MinSalary = model.EmpMinSalary;
        //                                experience.ExperienceInYear = model.EmpExperience;
        //                                experience.ContractTypeId = model.EmpEmploymentTypeId;
        //                                db.JobExperience.Add(experience);
        //                                db.SaveChanges();
        //                            }
        //                            else
        //                            {
        //                                return new JsonReturnDTO { icon = JsonIconEnum.error.ToString(), message = "Plz fill complete information", title = "Error" };

        //                            }




        //                        }
        //                        else
        //                        {


        //                            if (model.EmpFYPName == null)
        //                            {
        //                                return new JsonReturnDTO { icon = JsonIconEnum.error.ToString(), message = "FYP Field Not Empty", title = "Error" };
        //                            }


        //                            experience.FYPName = model.EmpFYPName;


        //                            experience.CompanyId = 26;

        //                            experience.Designation = "UnEmployed";


        //                            experience.PersonId = person.Id;



        //                            //    experience.IsLocked = true;
        //                            experience.Status = (short)StatusEnum.Active;
        //                        }
        //                        db.JobExperience.Add(experience);


        //                    }

        //                    else
        //                    {



        //                        var experienceData = person.JobExperience.Where(x => x.Status == (short)StatusEnum.Active).FirstOrDefault();


        //                        if (experienceData != null)
        //                        {  


        //                       if (model.EmpIsEmployed)
        //                        {




        //                                if (model.EmpMaxSalary != 0 && model.EmpMinSalary != 0 && model.EmpContactNo != null && model.EmpDesignation != null && model.EmpEmploymentTypeId != 0 && model.EmpjoiningDate != null)
        //                                {
        //                                    experienceData.Status = (short)StatusEnum.IsOld;
        //                                    db.Entry(experienceData).State = EntityState.Modified;



        //                                    JobExperience jobExp = new JobExperience();




        //                                    jobExp.CompanyId = model.EmpCompanyId;
        //                                    jobExp.OtherCompanyName = model.EmpOtherCompanyName;
        //                                    jobExp.Designation = model.EmpDesignation;
        //                                    jobExp.ContactNo = model.EmpContactNo;


        //                                    jobExp.StartDate = Convert.ToDateTime(model.EmpjoiningDate);
        //                                    jobExp.Enddate = Convert.ToDateTime(model.EmpleavingDate);
        //                                    jobExp.PersonId = person.Id;
        //                                    jobExp.Status = (short)StatusEnum.Active;


        //                                    jobExp.MaxSalary = model.EmpMaxSalary;
        //                                    jobExp.MinSalary = model.EmpMinSalary;
        //                                    jobExp.ExperienceInYear = model.EmpExperience;
        //                                    jobExp.ContractTypeId = model.EmpEmploymentTypeId;



        //                                    db.JobExperience.Add(jobExp);
        //                                }
        //                                else
        //                                {
        //                                    return new JsonReturnDTO { icon = JsonIconEnum.error.ToString(), message = "Plz fill complete information", title = "Error" };

        //                                }




        //                            }
        //                        else
        //                        {


        //                                if (model.EmpFYPName == null)
        //                                {
        //                                    return new JsonReturnDTO { icon = JsonIconEnum.error.ToString(), message = "FYP Field Not Empty", title = "Error" };
        //                                }

        //                                experienceData.Status = (short)StatusEnum.IsOld;
        //                            db.Entry(experienceData).State = EntityState.Modified;

        //                            JobExperience jobExperience = new JobExperience();

        //                            jobExperience.CompanyId = 26;
        //                            jobExperience.PersonId = person.Id;
        //                            jobExperience.Status = (short)StatusEnum.Active;
        //                            jobExperience.FYPName = model.EmpFYPName;
        //                            jobExperience.Designation = "UnEmployed";

        //                            db.JobExperience.Add(jobExperience);









        //                        }


        //                        }



        //                    }

        //                    db.SaveChanges();
        //                    trans.Commit();
        //                    return new JsonReturnDTO { icon = JsonIconEnum.success.ToString(), message = "Your data has been saved successfully", title = JsonIconEnum.success.ToString() };
        //                }



        //                else
        //                {
        //                    return new JsonReturnDTO { icon = JsonIconEnum.error.ToString(), message = "Unable to save the data.", title = "Error" };
        //                }
        //            }





        //            catch (Exception e)
        //            {
        //                return new JsonReturnDTO { icon = JsonIconEnum.error.ToString(), message = "Unable to save the data.", title = "Error" };
        //            }


        //        }
        //    }





        //}


        public JsonReturnDTO SaveNewEmployment(string userId, AddNewEmpDTO model)
        {
            using (var db = new CPRS_DatabaseContext())
            using (var trans = db.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                try
                {
                    var person = db.Person.SingleOrDefault(m => m.LoginId == userId);

                    if (person == null)
                    {
                        return new JsonReturnDTO
                        {
                            icon = JsonIconEnum.error.ToString(),
                            message = "Unable to save the data.",
                            title = "Error"
                        };
                    }

                    var existingExperience = db.JobExperience
                        .Where(x => x.PersonId == person.Id && x.Status == (short)StatusEnum.Active)
                        .OrderByDescending(x => x.Id)
                        .FirstOrDefault();

                    // -----------------------------
                    //  CASE 1: No Job Experience Yet
                    // -----------------------------
                    if (existingExperience == null)
                    {
                        var exp = new JobExperience();

                        if (model.EmpIsEmployed)
                        {
                            // Required fields check
                            if (model.EmpExperience == 0 || model.EmpMaxSalary == 0 ||
                                model.EmpMinSalary == 0 || string.IsNullOrEmpty(model.EmpContactNo) ||
                                string.IsNullOrEmpty(model.EmpDesignation) || model.EmpEmploymentTypeId == 0 ||
                                model.EmpjoiningDate == null)
                            {
                                return new JsonReturnDTO
                                {
                                    icon = JsonIconEnum.error.ToString(),
                                    message = "Please fill complete employment information.",
                                    title = "Error"
                                };
                            }

                            // Company Handling
                            if (model.EmpCompanyId == 1000)
                            {
                                exp.CompanyId = null;
                                exp.OtherCompanyName = model.EmpOtherCompanyName;
                            }
                            else
                            {
                                exp.CompanyId = model.EmpCompanyId;
                                exp.OtherCompanyName = null;
                            }

                            exp.Designation = model.EmpDesignation;
                            exp.ContactNo = model.EmpContactNo;
                            exp.StartDate = model.EmpjoiningDate;
                            exp.Enddate = null;
                            exp.PersonId = person.Id;
                            exp.Status = (short)StatusEnum.Active;

                            exp.MaxSalary = model.EmpMaxSalary;
                            exp.MinSalary = model.EmpMinSalary;
                            exp.ExperienceInYear = model.EmpExperience;
                            exp.ContractTypeId = model.EmpEmploymentTypeId;
                        }
                        else
                        {
                            // Unemployed block
                            if (string.IsNullOrEmpty(model.EmpFYPName))
                            {
                                return new JsonReturnDTO
                                {
                                    icon = JsonIconEnum.error.ToString(),
                                    message = "FYP Name cannot be empty.",
                                    title = "Error"
                                };
                            }

                            exp.CompanyId = 26;
                            exp.Designation = "UnEmployed";
                            exp.FYPName = model.EmpFYPName;
                            exp.PersonId = person.Id;
                            exp.Status = (short)StatusEnum.Active;
                        }

                        db.JobExperience.Add(exp);
                        db.SaveChanges();
                        trans.Commit();

                        return new JsonReturnDTO
                        {
                            icon = JsonIconEnum.success.ToString(),
                            message = "Your data has been saved successfully",
                            title = JsonIconEnum.success.ToString()
                        };
                    }

                    // -----------------------------
                    //  CASE 2: Existing Experience → Update
                    // -----------------------------
                    existingExperience.Status = (short)StatusEnum.IsOld;
                    db.Entry(existingExperience).State = EntityState.Modified;

                    var newExp = new JobExperience();
                    newExp.PersonId = person.Id;
                    newExp.Status = (short)StatusEnum.Active;

                    if (model.EmpIsEmployed)
                    {
                        if (model.EmpMaxSalary == 0 || model.EmpMinSalary == 0 ||
                            string.IsNullOrEmpty(model.EmpContactNo) ||
                            string.IsNullOrEmpty(model.EmpDesignation) ||
                            model.EmpEmploymentTypeId == 0 ||
                            model.EmpjoiningDate == null)
                        {
                            return new JsonReturnDTO
                            {
                                icon = JsonIconEnum.error.ToString(),
                                message = "Please fill complete employment information.",
                                title = "Error"
                            };
                        }

                        newExp.CompanyId = (model.EmpCompanyId == 1000) ? null : model.EmpCompanyId;
                        newExp.OtherCompanyName = (model.EmpCompanyId == 1000) ? model.EmpOtherCompanyName : null;

                        newExp.Designation = model.EmpDesignation;
                        newExp.ContactNo = model.EmpContactNo;
                        newExp.StartDate = model.EmpjoiningDate;
                        newExp.Enddate = model.EmpleavingDate;

                        newExp.MaxSalary = model.EmpMaxSalary;
                        newExp.MinSalary = model.EmpMinSalary;
                        newExp.ExperienceInYear = model.EmpExperience;
                        newExp.ContractTypeId = model.EmpEmploymentTypeId;
                    }
                    else
                    {
                        if (string.IsNullOrEmpty(model.EmpFYPName))
                        {
                            return new JsonReturnDTO
                            {
                                icon = JsonIconEnum.error.ToString(),
                                message = "FYP Name cannot be empty.",
                                title = "Error"
                            };
                        }

                        newExp.CompanyId = 26;
                        newExp.Designation = "UnEmployed";
                        newExp.FYPName = model.EmpFYPName;
                    }

                    db.JobExperience.Add(newExp);
                    db.SaveChanges();

                    trans.Commit();

                    return new JsonReturnDTO
                    {
                        icon = JsonIconEnum.success.ToString(),
                        message = "Your data has been saved successfully",
                        title = JsonIconEnum.success.ToString()
                    };
                }
                catch
                {
                    return new JsonReturnDTO
                    {
                        icon = JsonIconEnum.error.ToString(),
                        message = "Unable to save the data.",
                        title = "Error"
                    };
                }
            }
        }




        private static JsonReturnDTO SaveSecondaryEducation(
            string userId,
            int studyYears,
            int boardId,
            int programCategoryId,
            int batchYear,
            int passingYear,
            int totalMarks,
            int obtainedMarks,
            byte[]? marksheet,
            string? marksheetContentType,
            byte[]? certificate,
            string? certificateContentType)
        {
            JsonReturnDTO Error(string message) => new()
            {
                icon = JsonIconEnum.error.ToString(),
                message = message,
                title = "Error"
            };

            if (string.IsNullOrWhiteSpace(userId))
                return Error("Sign in before saving education information.");
            if (boardId <= 0 || programCategoryId <= 0 ||
                batchYear <= 0 || passingYear <= 0 ||
                batchYear > DateTime.Now.Year || passingYear > DateTime.Now.Year ||
                batchYear > passingYear || totalMarks <= 0 ||
                obtainedMarks < 0 || obtainedMarks > totalMarks)
            {
                return Error("Enter valid education details and marks.");
            }
            if (!IsValidEducationImage(marksheet, marksheetContentType) ||
                !IsValidEducationImage(certificate, certificateContentType))
            {
                return Error("Files must be JPG or PNG images and 500 KB or smaller.");
            }

            using var db = new CPRS_DatabaseContext();
            using var transaction = db.Database.BeginTransaction(IsolationLevel.Serializable);
            var isRejectedCgApplication = CgRejectedApplication.GetLatestRejectedApplicationId(db, userId).HasValue;
            var qualification = db.Qualification
                .Where(item => item.Person.LoginId == userId)
                .OrderByDescending(item => item.Id)
                .FirstOrDefault();
            if (qualification is null)
                return Error("Apply for Computing Graduate membership before saving education information.");

            var validBoard = db.Board.Any(board =>
                board.Id == boardId && board.Status == (short)StatusEnum.Active);
            var validProgram = db.ProgramCategory.Any(program =>
                program.Id == programCategoryId &&
                program.Status == (short)StatusEnum.Active &&
                program.ProgramLevel.Status == (short)StatusEnum.Active &&
                program.ProgramLevel.StudyYears == studyYears);
            if (!validBoard || !validProgram)
                return Error("Choose a valid Board and certification.");

            var education = db.UndergraduateQualification
                .Where(item => item.QualificationId == qualification.Id &&
                    item.ProgramCat.ProgramLevel.StudyYears == studyYears)
                .OrderByDescending(item => item.Id)
                .FirstOrDefault();
            if (education?.Islocked == true && !isRejectedCgApplication)
                return Error("This qualification is locked and cannot be changed.");

            var existingDocument = education is null
                ? null
                : db.UndergraduateDocument
                    .Where(document => document.UndergraduateId == education.Id)
                    .OrderByDescending(document => document.EntryDate)
                    .ThenByDescending(document => document.Id)
                    .FirstOrDefault();
            var savedMarksheet = marksheet ?? existingDocument?.MarkSheet;
            var savedCertificate = certificate ?? existingDocument?.Certificate;
            if (savedMarksheet is null || savedCertificate is null)
                return Error("Upload both the marksheet and certificate.");

            var percentage = Math.Round((double)obtainedMarks / totalMarks * 100, 2);
            if (education is null)
            {
                education = new UndergraduateQualification
                {
                    QualificationId = qualification.Id,
                    BoardId = boardId,
                    ProgramCatId = programCategoryId,
                    InTakeBatchYear = batchYear,
                    PassingYear = passingYear,
                    ObtainedMarks = obtainedMarks,
                    TotalMarks = totalMarks,
                    Percentage = percentage,
                    Islocked = false,
                    Status = (short)StatusEnum.Active,
                    IsDone = true
                };
                db.UndergraduateQualification.Add(education);
            }
            else
            {
                education.BoardId = boardId;
                education.ProgramCatId = programCategoryId;
                education.InTakeBatchYear = batchYear;
                education.PassingYear = passingYear;
                education.ObtainedMarks = obtainedMarks;
                education.TotalMarks = totalMarks;
                education.Percentage = percentage;
                education.Status = (short)StatusEnum.Active;
                education.IsDone = true;
            }

            db.SaveChanges();
            if (existingDocument is null)
            {
                db.UndergraduateDocument.Add(new UndergraduateDocument
                {
                    UndergraduateId = education.Id,
                    MarkSheet = savedMarksheet,
                    Certificate = savedCertificate,
                    EntryDate = DateTime.Now,
                    Status = (short)StatusEnum.Active
                });
            }
            else
            {
                existingDocument.MarkSheet = savedMarksheet;
                existingDocument.Certificate = savedCertificate;
                existingDocument.EntryDate = DateTime.Now;
                existingDocument.Status = (short)StatusEnum.Active;
            }
            db.SaveChanges();
            transaction.Commit();
            return new JsonReturnDTO
            {
                icon = JsonIconEnum.success.ToString(),
                message = "Data has been saved successfully.",
                title = "Success"
            };
        }

        private static bool IsValidEducationImage(byte[]? file, string? contentType)
        {
            if (file is null)
                return true;
            if (file.Length == 0 || file.Length > 500 * 1024)
                return false;

            var isJpeg = file.Length >= 3 && file[0] == 0xFF && file[1] == 0xD8 && file[2] == 0xFF;
            var isPng = file.Length >= 8 &&
                file.Take(8).SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A });
            return (isJpeg && string.Equals(contentType, "image/jpeg", StringComparison.OrdinalIgnoreCase)) ||
                (isPng && string.Equals(contentType, "image/png", StringComparison.OrdinalIgnoreCase));
        }

        private static string? ToEducationImageDataUrl(byte[]? file)
        {
            if (file is null)
                return null;

            var contentType = file.Length >= 3 && file[0] == 0xFF && file[1] == 0xD8 && file[2] == 0xFF
                ? "image/jpeg"
                : file.Length >= 8 && file.Take(8).SequenceEqual(
                    new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A })
                    ? "image/png"
                    : null;
            return contentType is null
                ? null
                : $"data:{contentType};base64,{Convert.ToBase64String(file)}";
        }

        public MatricInformationDTO GetMatricInfo(string userId)
        {
            MatricInformationDTO model = new MatricInformationDTO();
            try
            {
                using (CPRS_DatabaseContext db = new CPRS_DatabaseContext())
                {


                    var qualification = db.UndergraduateQualification
                        .AsNoTracking()
                        .Where(m => m.Qualification.Person.LoginId == userId
                            && m.ProgramCat.ProgramLevel.StudyYears == 10)
                        .OrderByDescending(m => m.Id)
                        .FirstOrDefault();
                    if (qualification != null)
                    {
                        model.BoardNameID = qualification.BoardId;
                        model.CertificateID = qualification.ProgramCatId;
                        if (qualification.InTakeBatchYear != null)
                            model.BatchYearID = (int)qualification.InTakeBatchYear;
                        if (qualification.PassingYear != null)
                            model.PassingYearID = (int)qualification.PassingYear;
                        if (qualification.Percentage != null)
                            model.Percentage = (float)qualification.Percentage;
                        if (qualification.TotalMarks != null)
                            model.Totalmarks = (int)qualification.TotalMarks;
                        if (qualification.ObtainedMarks != null)
                            model.ObtainedMarks = (int)qualification.ObtainedMarks;
                        model.IsDone = qualification.IsDone ?? false;

                    }

                    var document = db.UndergraduateDocument
                        .AsNoTracking()
                        .Where(item => item.Undergraduate.Qualification.Person.LoginId == userId &&
                            item.Undergraduate.ProgramCat.ProgramLevel.StudyYears == 10 &&
                            item.Status == (short)StatusEnum.Active)
                        .OrderByDescending(item => item.EntryDate)
                        .ThenByDescending(item => item.Id)
                        .FirstOrDefault();
                    if (document is not null)
                    {
                        model.MarksheetFile = ToEducationImageDataUrl(document.MarkSheet);
                        model.CertificateFile = ToEducationImageDataUrl(document.Certificate);
                    }

                    return model;

                }
            }
            catch (Exception e)
            {
                Trace.TraceError("Unable to load matric information: {0}", e);
                throw;
            }
        }
        public InterInformationDTO GetInterInfo(string userId)
        {
            InterInformationDTO model = new InterInformationDTO();
            try
            {
                using (CPRS_DatabaseContext db = new CPRS_DatabaseContext())
                {


                    var qualification = db.UndergraduateQualification
                        .AsNoTracking()
                        .Where(m => m.Qualification.Person.LoginId == userId
                            && m.ProgramCat.ProgramLevel.StudyYears == 12)
                        .OrderByDescending(m => m.Id)
                        .FirstOrDefault();
                    if (qualification != null)
                    {
                        model.BoardNameID = qualification.BoardId;
                        model.CertificateID = qualification.ProgramCatId;
                        if (qualification.InTakeBatchYear != null)
                            model.BatchYearID = (int)qualification.InTakeBatchYear;
                        if (qualification.PassingYear != null)
                            model.PassingYearID = (int)qualification.PassingYear;
                        if (qualification.Percentage != null)
                            model.Percentage = (float)qualification.Percentage;
                        if (qualification.TotalMarks != null)
                            model.Totalmarks = (int)qualification.TotalMarks;
                        if (qualification.ObtainedMarks != null)
                            model.ObtainedMarks = (int)qualification.ObtainedMarks;
                        model.IsDone = qualification.IsDone ?? false;

                    }

                    var qualificationDoc = db.UndergraduateDocument
                        .AsNoTracking()
                        .Where(m => m.Undergraduate.Qualification.Person.LoginId == userId
                            && m.Undergraduate.ProgramCat.ProgramLevel.StudyYears == 12
                            && m.Status == (short)StatusEnum.Active)
                        .OrderByDescending(m => m.EntryDate)
                        .ThenByDescending(m => m.Id)
                        .FirstOrDefault();
                    if (qualificationDoc != null)
                    {
                        model.MarksheetFile = ToEducationImageDataUrl(qualificationDoc.MarkSheet);
                        model.CertificateFile = ToEducationImageDataUrl(qualificationDoc.Certificate);
                    }

                    return model;

                }
            }
            catch (Exception e)
            {
                Trace.TraceError("Unable to load intermediate information: {0}", e);
                throw;
            }
        }
        public GraduationInformationDTO GetGraduateInfo(string userId)
        {
            GraduationInformationDTO model = new GraduationInformationDTO();
            try
            {
                using (CPRS_DatabaseContext db = new CPRS_DatabaseContext())
                {
                    var isRejectedCgApplication = CgRejectedApplication.GetLatestRejectedApplicationId(db, userId).HasValue;
                    var qualification = db.GraduateQualification
                        .AsNoTracking()
                        .Where(m => m.Qualification.Person.LoginId == userId
                            && m.ProgramCat.ProgramLevelId == 1
                            && m.Status != (short)StatusEnum.InActive)
                        .OrderByDescending(m => m.Id)
                        .Select(m => new
                        {
                            m.Id,
                            m.InstituteId,
                            m.ProgramCatId,
                            m.IntakeBatchYear,
                            m.IntakeBatchSession,
                            m.CompletionYear,
                            DegreeAwardingInstituteID = (int?)m.DegreeAwardingId,
                            IsAffiliated = (bool?)m.IsAffiliated,
                            m.IsLocked,
                            m.IsAccreditated,
                            InstituteName = m.Institute == null ? null : (string?)m.Institute.Name,
                            ProgramName = m.ProgramCat == null ? null : (string?)m.ProgramCat.Name,
                            DegreeAwardingInstituteName = m.DegreeAwarding == null ? null : (string?)m.DegreeAwarding.Name,
                            m.ObtainedCgpa,
                            m.TotalCgpa,
                            m.HecAttestedDegree,
                            TicketNumber = (string?)m.HecticketNumber,
                            IsDone = (bool?)m.IsDone
                        })
                        .FirstOrDefault();
                    if (qualification != null)
                    {
                        model.InstituteID = qualification.InstituteId;
                        model.ProgramCategoryID = qualification.ProgramCatId;
                        model.IntakeBatchYearID = qualification.IntakeBatchYear;
                        model.IntakeBatchSessionID = qualification.IntakeBatchSession;
                        model.CompletionYear = qualification.CompletionYear;
                        model.DegreeAwardingInstituteID = qualification.DegreeAwardingInstituteID;
                        model.IsAffiliated = qualification.IsAffiliated ?? false;
                        model.IsLocked = qualification.IsLocked && !isRejectedCgApplication;
                        model.IsAccredited = qualification.IsAccreditated;
                        model.Institute = qualification.InstituteName;

                        model.IsTicketNumberRequired = qualification.HecAttestedDegree == true;
                        model.ProgramCat = qualification.ProgramName;

                        if (qualification.IsAffiliated != null)
                            model.InstituteType = qualification.IsAffiliated != false ? "Affiliated" : "Campus";

                        if (qualification.DegreeAwardingInstituteID != null)
                            model.DegreeAwardingInstituteName = qualification.DegreeAwardingInstituteName;

                        model.IntakeBatchYear = qualification.IntakeBatchYear.ToString();
                        model.IntakeBatchSession = ((SessionEnum)qualification.IntakeBatchSession).ToString();
                        model.PassingYear = qualification.CompletionYear.ToString();
                        if (qualification.ObtainedCgpa != null)
                            model.ObtainedCGPA = (float)qualification.ObtainedCgpa;
                        if (qualification.TotalCgpa != null)
                            model.TotalCGPA = (float)qualification.TotalCgpa;
                        model.IsAttested = qualification.HecAttestedDegree;
                        model.TicketNumber = qualification.TicketNumber;
                        model.IsDone = qualification.IsDone ?? false;

                    }

                    var qualificationDoc = qualification == null
                        ? null
                        : db.GraduateDocument
                            .AsNoTracking()
                            .Where(m => m.GraduateId == qualification.Id
                                && m.Status == (short)StatusEnum.Active)
                            .OrderByDescending(m => m.EntryDate)
                            .ThenByDescending(m => m.Id)
                            .FirstOrDefault();
                    if (qualificationDoc != null)
                    {
                        model.Transcript1 = ToGraduateImageDataUrl(qualificationDoc.Transcript1);
                        model.Transcript2 = ToGraduateImageDataUrl(qualificationDoc.Transcript2);
                        model.Degree = ToGraduateImageDataUrl(qualificationDoc.Degree);
                    }

                    return model;

                }
            }
            catch (Exception e)
            {
                Trace.TraceError("Unable to load graduate information: {0}", e);
                throw;
            }
        }



        public ReviewApplicationDTO GetReviewMatricInfo(string userId)
        {
            ReviewApplicationDTO model = new ReviewApplicationDTO();
            try
            {
                using (CPRS_DatabaseContext db = new CPRS_DatabaseContext())
                {


                    var qualification = db.UndergraduateQualification
                        .AsNoTracking()
                        .Include(m => m.Board)
                        .Include(m => m.ProgramCat)
                        .Where(m => m.Qualification.Person.LoginId == userId
                            && m.ProgramCat.ProgramLevel.StudyYears == 10)
                        .OrderByDescending(m => m.Id)
                        .FirstOrDefault();
                    if (qualification != null)
                    {
                        if (qualification.BoardId != null)
                            model.MatricBoardName = qualification.Board?.Name?.Trim();
                        if (qualification.ProgramCatId != null)
                            model.MatricCertificate = qualification.ProgramCat?.Name?.Trim();
                        if (qualification.InTakeBatchYear != null)
                            model.MatricBatchYear = qualification.InTakeBatchYear.ToString();
                        if (qualification.PassingYear != null)
                            model.MatricPassingYear = qualification.PassingYear.ToString();
                        if (qualification.Percentage != null)
                            model.MatricPercentage = String.Format("{0:.##}", qualification.Percentage).ToString();
                            
                        if (qualification.TotalMarks != null)
                            model.MatricTotalmarks = qualification.TotalMarks.ToString();
                        if (qualification.ObtainedMarks != null)
                            model.MatricObtainedMarks = qualification.ObtainedMarks.ToString();

                        var qualificationDoc = db.UndergraduateDocument
                            .AsNoTracking()
                            .Where(document => document.UndergraduateId == qualification.Id &&
                                document.Status == (short)StatusEnum.Active)
                            .OrderByDescending(document => document.EntryDate)
                            .ThenByDescending(document => document.Id)
                            .Select(document => new { document.MarkSheet, document.Certificate })
                            .FirstOrDefault();
                        if (qualificationDoc?.MarkSheet is { Length: > 0 })
                            model.MatricMarksheetDocument = $"data:image;base64,{Convert.ToBase64String(qualificationDoc.MarkSheet)}";
                        if (qualificationDoc?.Certificate is { Length: > 0 })
                            model.MatricCertificateDocument = $"data:image;base64,{Convert.ToBase64String(qualificationDoc.Certificate)}";
                    }

                    return model;

                }
            }
            catch (Exception e)
            {
                Trace.TraceError("Unable to load matric review information: {0}", e);
                throw;
            }
        }
        public ReviewApplicationDTO GetReviewInterInfo(string userId)
        {
            ReviewApplicationDTO model = new ReviewApplicationDTO();
            try
            {
                using (CPRS_DatabaseContext db = new CPRS_DatabaseContext())
                {


                    var qualification = db.UndergraduateQualification
                        .AsNoTracking()
                        .Include(m => m.Board)
                        .Include(m => m.ProgramCat)
                        .Where(m => m.Qualification.Person.LoginId == userId
                            && m.ProgramCat.ProgramLevel.StudyYears == 12)
                        .OrderByDescending(m => m.Id)
                        .FirstOrDefault();
                    if (qualification != null)
                    {
                        if (qualification.BoardId != null)
                            model.InterBoardName = qualification.Board?.Name?.Trim();
                        if (qualification.ProgramCatId != null)
                            model.InterCertificate = qualification.ProgramCat?.Name?.Trim();
                        if (qualification.InTakeBatchYear != null)
                            model.InterBatchYear = qualification.InTakeBatchYear.ToString();
                        if (qualification.PassingYear != null)
                            model.InterPassingYear = qualification.PassingYear.ToString();
                        if (qualification.Percentage != null)
                            model.InterPercentage = String.Format("{0:.##}", qualification.Percentage).ToString();
                        if (qualification.TotalMarks != null)
                            model.InterTotalmarks = qualification.TotalMarks.ToString();
                        if (qualification.ObtainedMarks != null)
                            model.InterObtainedMarks = qualification.ObtainedMarks.ToString();

                    }

                    var qualificationDoc = db.UndergraduateDocument
                        .AsNoTracking()
                        .Where(m => m.Undergraduate.Qualification.Person.LoginId == userId
                            && m.Undergraduate.ProgramCat.ProgramLevel.StudyYears == 12
                            && m.Status == (short)StatusEnum.Active)
                        .OrderByDescending(m => m.EntryDate)
                        .ThenByDescending(m => m.Id)
                        .FirstOrDefault();
                    if (qualificationDoc != null)
                    {
                        if (qualificationDoc.MarkSheet != null && qualificationDoc.MarkSheet.Count() != 0)
                            model.InterMarksheet = String.Format("data:image;base64,{0}", Convert.ToBase64String(qualificationDoc.MarkSheet));

                        if (qualificationDoc.Certificate != null && qualificationDoc.Certificate.Count() != 0)
                            model.IntermediateCertificate = String.Format("data:image;base64,{0}", Convert.ToBase64String(qualificationDoc.Certificate));
                    }

                    return model;

                }
            }
            catch (Exception e)
            {
                Trace.TraceError("Unable to load intermediate review information: {0}", e);
                throw;
            }
        }
        public ReviewApplicationDTO GetReviewGraduateInfo(string userId)
        {
            ReviewApplicationDTO model = new ReviewApplicationDTO();
            try
            {
                using (CPRS_DatabaseContext db = new CPRS_DatabaseContext())
                {
                    var qualification = db.GraduateQualification
                        .AsNoTracking()
                        .Where(m => m.Qualification.Person.LoginId == userId
                            && m.ProgramCat.ProgramLevel.StudyYears == 16)
                        .OrderByDescending(m => m.Id)
                        .Select(m => new
                        {
                            m.Id,
                            m.InstituteId,
                            InstituteName = m.Institute.Name ?? "",
                            m.ProgramCatId,
                            ProgramName = m.ProgramCat.Name ?? "",
                            m.IsAffiliated,
                            m.DegreeAwardingId,
                            DegreeAwardingInstituteName = m.DegreeAwarding == null ? "" : m.DegreeAwarding.Name ?? "",
                            m.IntakeBatchYear,
                            m.IntakeBatchSession,
                            m.CompletionYear,
                            m.ObtainedCgpa,
                            m.TotalCgpa,
                            m.HecAttestedDegree,
                            m.HecticketNumber,
                            m.IsAccreditated
                        })
                        .FirstOrDefault();

                    if (qualification != null)
                    {
                        if (qualification.InstituteId != null)
                            model.Institute = qualification.InstituteName ?? "";
                        if (qualification.ProgramCatId != null)
                            model.ProgramCat = qualification.ProgramName ?? "";
                        if (qualification.IsAffiliated != null)
                            model.InstituteType = qualification.IsAffiliated != false ? "Affiliated" : "Campus";
                        if (qualification.DegreeAwardingId != null)
                            model.DegreeAwardingInstituteName = qualification.DegreeAwardingInstituteName ?? "";
                        if (qualification.IntakeBatchYear != null)
                            model.IntakeBatchYear = qualification.IntakeBatchYear.ToString();
                        if (qualification.IntakeBatchSession != null)
                            model.IntakeBatchSession = ((SessionEnum)qualification.IntakeBatchSession).ToString();
                        if (qualification.CompletionYear != null)
                            model.PassingYear = qualification.CompletionYear.ToString();
                        if (qualification.ObtainedCgpa != null)
                            model.CGPA = String.Format("{0:.##}", qualification.ObtainedCgpa).ToString();
                        if (qualification.TotalCgpa != null)
                            model.TotalCGPA = qualification.TotalCgpa.ToString();
                        model.IsAttested = qualification.HecAttestedDegree;
                        if (qualification.HecticketNumber != null)
                            model.TicketNumber = qualification.HecticketNumber;
                        model.IsAccredited = qualification.IsAccreditated;
                    }

                    model.IsTicketNumberRequired = qualification?.HecAttestedDegree == true;

                    var qualificationDoc = qualification == null
                        ? null
                        : db.GraduateDocument
                            .AsNoTracking()
                            .Where(m => m.GraduateId == qualification.Id
                                && m.Status == (short)StatusEnum.Active)
                            .OrderByDescending(m => m.EntryDate)
                            .ThenByDescending(m => m.Id)
                            .Select(m => new
                            {
                                m.Transcript1,
                                m.Transcript2,
                                m.Degree
                            })
                            .FirstOrDefault();
                    if (qualificationDoc?.Transcript1 is { Length: > 0 } transcript1)
                        model.Transcript1 = String.Format("data:image;base64,{0}", Convert.ToBase64String(transcript1));
                    if (qualificationDoc?.Transcript2 is { Length: > 0 } transcript2)
                        model.Transcript2Optional = String.Format("data:image;base64,{0}", Convert.ToBase64String(transcript2));
                    if (qualificationDoc?.Degree is { Length: > 0 } degree)
                        model.Degree = String.Format("data:image;base64,{0}", Convert.ToBase64String(degree));

                    return model;
                }
            }
            catch (Exception e)
            {
                Trace.TraceError("Unable to load graduate review information: {0}", e);
                throw;
            }
        }



        public CgApplicationProgressDTO GetCgApplicationProgress(string userId)
        {
            using var db = new CPRS_DatabaseContext();
            var progress = new CgApplicationProgressDTO
            {
                Steps = new Dictionary<string, bool>
                {
                    ["personal"] = false,
                    ["mailing"] = false,
                    ["permanent"] = false,
                    ["documents"] = false,
                    ["matric"] = false,
                    ["intermediate"] = false,
                    ["undergrad"] = false,
                    ["experience"] = false
                }
            };

            var membershipApplication = db.MembershipApplication
                .AsNoTracking()
                .Where(application => application.Person.LoginId == userId &&
                    application.MembershipCatId == (short)MembershipCategoryEnum.Computing_Graduate)
                .OrderByDescending(application => application.CreatedDate)
                .ThenByDescending(application => application.Id)
                .Select(application => new { application.Id, application.Status, application.Islocked })
                .FirstOrDefault();
            var hasRejectedOrCancelledLatestChange = membershipApplication is not null &&
                db.MemChangeSet.AsNoTracking().Any(change =>
                    change.ApplicationId == membershipApplication.Id &&
                    change.IsLatest == true &&
                    (change.Status == (short)StatusEnum.Rejected ||
                     change.Status == (short)StatusEnum.InActive));
            progress.IsSubmitted = membershipApplication is not null && !hasRejectedOrCancelledLatestChange &&
                (membershipApplication.Status == (short)MemApplicationStatusEnum.Application_Submission ||
                 membershipApplication.Islocked == true);

            var person = db.Person
                .AsNoTracking()
                .Where(candidate => candidate.LoginId == userId)
                .Select(candidate => new
                {
                    candidate.Id,
                    candidate.Name,
                    candidate.FatherName,
                    candidate.MotherName,
                    candidate.Cnic,
                    candidate.PassportNumber,
                    candidate.Dob,
                    candidate.Email,
                    candidate.Nationality,
                    candidate.PhoneNumber,
                    candidate.Religion,
                    candidate.GenderId,
                    candidate.IsPakistani,
                    HasMailingAddress = candidate.MailingAddress != null &&
                        candidate.MailingAddress.Address1 != null && candidate.MailingAddress.Address1 != "" &&
                        candidate.MailingAddress.CityId != null && candidate.MailingAddress.DistrictId != null &&
                        candidate.MailingAddress.RegionId != null && candidate.MailingAddress.CountryId != null,
                    HasDomicileAddress = candidate.DomicileDetail != null &&
                        candidate.DomicileDetail.Address1 != null && candidate.DomicileDetail.Address1 != "" &&
                        candidate.DomicileDetail.CityId != null && candidate.DomicileDetail.DistrictId != null &&
                        candidate.DomicileDetail.RegionId != null && candidate.DomicileDetail.CountryId != null,
                    HasProfilePhoto = candidate.PersonPhoto.Any(photo =>
                        photo.Status == (short)StatusEnum.Active && photo.Photo != null),
                    HasIdentityDocuments = candidate.PersonDocument.Any(document =>
                        document.Status == (short)StatusEnum.Active &&
                        document.CnicFront != null && document.CnicBack != null)
                })
                .FirstOrDefault();

            if (person is not null)
            {
                progress.Steps["personal"] =
                    !string.IsNullOrWhiteSpace(person.Name) &&
                    !string.IsNullOrWhiteSpace(person.FatherName) &&
                    !string.IsNullOrWhiteSpace(person.MotherName) &&
                    person.Dob != default &&
                    !string.IsNullOrWhiteSpace(person.Email) &&
                    !string.IsNullOrWhiteSpace(person.Nationality) &&
                    !string.IsNullOrWhiteSpace(person.PhoneNumber) &&
                    person.Religion is > 0 && person.GenderId is > 0 &&
                    (person.IsPakistani == true
                        ? !string.IsNullOrWhiteSpace(person.Cnic)
                        : person.IsPakistani == false && !string.IsNullOrWhiteSpace(person.PassportNumber));
                progress.Steps["mailing"] = person.HasMailingAddress;
                progress.Steps["permanent"] = person.HasDomicileAddress;
                progress.Steps["documents"] = person.HasProfilePhoto && person.HasIdentityDocuments;
            }

            var educationRecords = db.UndergraduateQualification
                .AsNoTracking()
                .Where(qualification => qualification.Qualification.Person.LoginId == userId &&
                    (qualification.ProgramCat.ProgramLevel.StudyYears == 10 ||
                     qualification.ProgramCat.ProgramLevel.StudyYears == 12))
                .OrderByDescending(qualification => qualification.Id)
                .Select(qualification => new
                {
                    StudyYears = qualification.ProgramCat.ProgramLevel.StudyYears,
                    qualification.BoardId,
                    qualification.ProgramCatId,
                    qualification.InTakeBatchYear,
                    qualification.PassingYear,
                    qualification.ObtainedMarks,
                    qualification.TotalMarks,
                    HasRequiredUploads = qualification.UndergraduateDocument.Any(document =>
                        document.Status == (short)StatusEnum.Active &&
                        document.MarkSheet != null && document.Certificate != null)
                })
                .ToList();
            var matric = educationRecords.FirstOrDefault(qualification => qualification.StudyYears == 10);
            progress.Steps["matric"] = matric is not null && matric.BoardId > 0 && matric.ProgramCatId > 0 &&
                matric.InTakeBatchYear is > 0 && matric.PassingYear is > 0 &&
                matric.ObtainedMarks is > 0 && matric.TotalMarks is > 0 && matric.HasRequiredUploads;
            var intermediate = educationRecords.FirstOrDefault(qualification => qualification.StudyYears == 12);
            progress.Steps["intermediate"] = intermediate is not null && intermediate.BoardId > 0 &&
                intermediate.ProgramCatId > 0 && intermediate.InTakeBatchYear is > 0 &&
                intermediate.PassingYear is > 0 && intermediate.ObtainedMarks is > 0 &&
                intermediate.TotalMarks is > 0 && intermediate.HasRequiredUploads;

            var graduate = db.GraduateQualification
                .AsNoTracking()
                .Where(qualification => qualification.Qualification.Person.LoginId == userId &&
                    qualification.ProgramCat.ProgramLevelId == 1 &&
                    qualification.Status != (short)StatusEnum.InActive)
                .OrderByDescending(qualification => qualification.Id)
                .Select(qualification => new
                {
                    qualification.InstituteId,
                    qualification.ProgramCatId,
                    qualification.IntakeBatchYear,
                    qualification.IntakeBatchSession,
                    qualification.CompletionYear,
                    qualification.ObtainedCgpa,
                    qualification.TotalCgpa,
                    qualification.IsAffiliated,
                    qualification.DegreeAwardingId,
                    qualification.IsAccreditated,
                    qualification.HecAttestedDegree,
                    qualification.HecticketNumber,
                    HasRequiredUploads = qualification.GraduateDocument.Any(document =>
                        document.Status == (short)StatusEnum.Active &&
                        document.Transcript1 != null && document.Degree != null)
                })
                .FirstOrDefault();
            progress.IsAccredited = graduate is null ? null : graduate.IsAccreditated;
            progress.Steps["undergrad"] = graduate is not null && graduate.InstituteId > 0 &&
                graduate.ProgramCatId > 0 && graduate.IntakeBatchYear > 0 &&
                graduate.IntakeBatchSession > 0 && graduate.CompletionYear > 0 &&
                graduate.ObtainedCgpa is > 0 && graduate.TotalCgpa is > 0 &&
                (graduate.IsAffiliated != true || graduate.DegreeAwardingId is > 0) &&
                (!graduate.HecAttestedDegree || !string.IsNullOrWhiteSpace(graduate.HecticketNumber)) &&
                graduate.HasRequiredUploads;

            var experience = db.JobExperience
                .AsNoTracking()
                .Where(record => record.Person.LoginId == userId &&
                    record.Status == (short)StatusEnum.Active)
                .OrderByDescending(record => record.Id)
                .Select(record => new
                {
                    record.FYPName,
                    record.CompanyId,
                    record.OtherCompanyName,
                    record.Designation,
                    record.ContractTypeId,
                    record.ContactNo,
                    record.MinSalary,
                    record.MaxSalary,
                    record.ExperienceInYear,
                    record.StartDate
                })
                .FirstOrDefault();
            progress.Steps["experience"] = experience is not null &&
                (!string.IsNullOrWhiteSpace(experience.FYPName) ||
                 (experience.FYPName is null &&
                  (experience.CompanyId is > 0 || !string.IsNullOrWhiteSpace(experience.OtherCompanyName)) &&
                  !string.IsNullOrWhiteSpace(experience.Designation) &&
                  experience.ContractTypeId is >= 1 and <= 3 &&
                  !string.IsNullOrWhiteSpace(experience.ContactNo) &&
                  experience.MinSalary is > 0 && experience.MaxSalary is > 0 &&
                  experience.MinSalary <= experience.MaxSalary &&
                  experience.ExperienceInYear is > 0 && experience.StartDate is not null));

            var stepTitles = new Dictionary<string, string>
            {
                ["personal"] = "Personal details",
                ["mailing"] = "Mailing address",
                ["permanent"] = "Domicile Address",
                ["documents"] = "Identity documents",
                ["matric"] = "Matric / O-Level",
                ["intermediate"] = "Intermediate / A-Level",
                ["undergrad"] = "Undergraduate qualification",
                ["experience"] = "Employment information"
            };
            progress.MissingSteps = progress.Steps
                .Where(step => !step.Value)
                .Select(step => stepTitles[step.Key])
                .ToList();
            return progress;
        }

        // Employment Info

        public EmploymentDTO GetCgEmploymentInformation(string userId)
        {
            using var db = new CPRS_DatabaseContext();
            var saved = db.JobExperience
                .AsNoTracking()
                .Where(experience => experience.Person.LoginId == userId &&
                    experience.Status == (short)StatusEnum.Active)
                .OrderByDescending(experience => experience.Id)
                .Select(experience => new EmploymentDTO
                {
                    CompanyId = experience.CompanyId ?? 0,
                    CompanyName = experience.Company == null ? null : experience.Company.Name,
                    OtherCompanyName = experience.OtherCompanyName,
                    FYPProjectName = experience.FYPName,
                    EmploymentTypeId = experience.ContractTypeId ?? 0,
                    Designation = experience.Designation,
                    ContactNo = experience.ContactNo,
                    MaxSalary = experience.MaxSalary ?? 0,
                    MinSalary = experience.MinSalary ?? 0,
                    joiningDate = experience.StartDate,
                    leavingDate = experience.Enddate,
                    Experience = experience.ExperienceInYear ?? 0,
                    IsEmployed = experience.FYPName == null,
                    IsDone = true
                })
                .FirstOrDefault();

            return saved ?? new EmploymentDTO { IsDone = false };
        }

        public ReviewApplicationDTO GetEmploymentInfo(string userId)
        {
            ReviewApplicationDTO model = new ReviewApplicationDTO();
            try
            {
                using (CPRS_DatabaseContext db = new CPRS_DatabaseContext())
                {


                    var experience = db.JobExperience
                        .AsNoTracking()
                        .Include(m => m.Company)
                        .Where(m => m.Person.LoginId == userId
                            && m.Status == (short)StatusEnum.Active)
                        .OrderByDescending(m => m.Id)
                        .FirstOrDefault();
                    if (experience != null)
                    {
                        //if (experience.InstituteId != null)
                        //{
                        //    var qual = db.Institute.SingleOrDefault(m => m.Id == qualification.InstituteId);
                        //    model.Institute = qual.Name;

                        //}

                        //Comment
                        //if(qualification.HecAttestedDegree != true)
                        //{
                        //    model.IsTicketNumberRequired = false;
                        //}
                        //else
                        //{
                        //    model.IsTicketNumberRequired = true;
                        //}
                        model.Experience = experience.ExperienceInYear;
                        model.EmploymentType = experience.ContractTypeId switch
                        {
                            1 => "Full-time",
                            2 => "Part-time",
                            3 => "Temporary",
                            _ => null
                        };
                        
                        if (experience.CompanyId != null)
                        {
                            model.CompanyId = (int)experience.CompanyId;
                            model.CompanyName = experience.Company?.Name;

                        }
                        if (experience.Designation != null)
                        {
                            model.Designation = experience.Designation;

                        }




                        if (experience.ContactNo != null)
                            model.ContactNo = experience.ContactNo;
                        if (experience.ContractTypeId != null)
                            model.EmploymentTypeId =(int) experience.ContractTypeId;

                        if (experience.FYPName != null)
                            model .FYPProjectName = experience.FYPName;
                        if (experience.MaxSalary != null)
                            model.MaxSalary = (int)experience.MaxSalary;

                        if (experience.MinSalary != null)
                            model.MinSalary = (int)experience.MinSalary;

                         if (experience.StartDate != null)
                            model.joiningDate = experience.StartDate.ToString();
                        if (experience.Enddate != null)
                            model.leavingDate = experience.Enddate.ToString();





                    }

                    //var qualificationDoc = db.GraduateDocument
                    //    .SingleOrDefault(m => m.Graduate.Qualification.Person.LoginId == userId && m.Graduate.ProgramCat.ProgramLevel.StudyYears == 16);
                    //if (qualificationDoc != null)
                    //{
                    //    if (qualificationDoc.Transcript1 != null)
                    //        model.Transcript1 = String.Format("data:image/jpg;base64,{0}", Convert.ToBase64String(qualificationDoc.Transcript1));
                    //    if (qualificationDoc.Transcript2 != null)
                    //        model.Transcript2 = String.Format("data:image/jpg;base64,{0}", Convert.ToBase64String(qualificationDoc.Transcript2));
                    //    if (qualificationDoc.Degree != null)
                    //        model.Degree = String.Format("data:image/jpg;base64,{0}", Convert.ToBase64String(qualificationDoc.Degree));
                    //}

                    //return model;

                    return model;


                }
            }
            catch (Exception e)
            {
                Trace.TraceError("Unable to load employment information: {0}", e);
                throw;
            }
        }




    }
}
