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

        public async Task<StringReturnDTO> ApplyForCG(
            string UserId,
            AddGraduationInfoDTO model,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(UserId))
                return new StringReturnDTO { IsError = true, message = "Sign in before applying." };

            if (model.InstituteID <= 0 || model.ProgramCategoryID <= 0 ||
                model.IntakeBatchYear < 1975 || model.IntakeBatchYear > DateTime.Now.Year - 4 ||
                model.IntakeBatchSession is not (int)SessionEnum.Spring and not (int)SessionEnum.Fall)
            {
                return new StringReturnDTO { IsError = true, message = "Choose valid graduate application details." };
            }
            if (model.CompletionYear < model.IntakeBatchYear)
            {
                return new StringReturnDTO
                {
                    IsError = true,
                    message = "Completion year cannot be earlier than the batch year."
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
                    candidate.DegreeAwardingInstituteId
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
            if (institute.IsAffiliated && institute.DegreeAwardingInstituteId is null)
            {
                return new StringReturnDTO
                {
                    IsError = true,
                    message = "The selected affiliated institution has no degree-awarding institution configured."
                };
            }

            var accredited = false;
            var hecAttestedDegree = true;
            AASStudentVerificationResponseDTO? aasResponse = null;
            if (_aasEnabled)
            {
                var query = new AASStudentVerificationQueryDTO
                {
                    IsWithCNIC = hasCnic,
                    CNIC = hasCnic ? person.Cnic : null,
                    Passport = hasCnic ? null : person.PassportNumber,
                    ProgramCategoryID = model.ProgramCategoryID,
                    InstID = model.InstituteID,
                    BYear = model.IntakeBatchYear,
                    BSession = model.IntakeBatchSession
                };
                aasResponse = await _aasClient.AccreditStatusForCGAsync(query, cancellationToken);
                if (aasResponse.Code == 0)
                {
                    return new StringReturnDTO
                    {
                        IsError = true,
                        message = string.IsNullOrWhiteSpace(aasResponse.Message)
                            ? "AAS could not verify this application."
                            : $"AAS could not verify this application: {aasResponse.Message}"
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
            try
            {
                using (CPRS_DatabaseContext db = new CPRS_DatabaseContext())
                {
                    var personqualification = db.Qualification
                        .Where(m => m.Person.LoginId == UserId)
                        .OrderByDescending(m => m.Id)
                        .FirstOrDefault();
                    var qualification = new Qualification();
                    if (personqualification == null)
                    {
                        return new JsonReturnDTO { icon = JsonIconEnum.error.ToString(), message = "Unable to save the information", title = "Error" };
                    }
                    else
                    {
                        qualification = personqualification;
                    }
                    var matric = db.UndergraduateQualification
                        .Where(m => m.QualificationId == qualification.Id
                            && m.ProgramCat.ProgramLevel.StudyYears == 10)
                        .OrderByDescending(m => m.Id)
                        .FirstOrDefault();
                    if (matric == null)
                    {
                        UndergraduateQualification undergraduateQualification = new UndergraduateQualification();
                        undergraduateQualification.QualificationId = qualification.Id;
                        undergraduateQualification.BoardId = model.BoardNameID;
                        undergraduateQualification.ProgramCatId = model.CertificateID;
                        //undergraduateQualification.InTakeBatchYear = model.BatchYearID;
                        undergraduateQualification.PassingYear = model.PassingYearID;
                        if (model.ObtainedMarks != 0 && model.Totalmarks != 0)
                        {
                            undergraduateQualification.ObtainedMarks = model.ObtainedMarks;
                            undergraduateQualification.TotalMarks = model.Totalmarks;
                        }
                        if (model.Percentage != 0)
                        {
                            undergraduateQualification.Percentage = model.Percentage;
                        }
                        undergraduateQualification.Islocked = false;
                        undergraduateQualification.Status = (short)StatusEnum.Active;
                        undergraduateQualification.IsDone = true;
                        db.UndergraduateQualification.Add(undergraduateQualification);
                    }
                    else
                    {
                        if(matric.Islocked==true)
                        {
                            return new JsonReturnDTO { icon = JsonIconEnum.error.ToString(), message = "your Qualification is locked", title = "Error" };
                        }
                        matric.BoardId = model.BoardNameID;
                        matric.ProgramCatId = model.CertificateID;
                        //matric.InTakeBatchYear = model.BatchYearID;
                        matric.PassingYear = model.PassingYearID;
                        if (model.ObtainedMarks != 0 && model.Totalmarks != 0)
                        {
                            matric.ObtainedMarks = model.ObtainedMarks;
                            matric.TotalMarks = model.Totalmarks;
                        }
                        if (model.Percentage != 0)
                        {
                            matric.Percentage = model.Percentage;
                        }
                        matric.Islocked = false;
                        matric.Status = (short)StatusEnum.Active;
                    }
                    db.SaveChanges();
                    return new JsonReturnDTO { icon = JsonIconEnum.success.ToString(), message = "Data has been saved successfully", title = "Success" };
                }
            }
            catch (Exception e)
            {
                Trace.TraceError("Unable to save matric information: {0}", e);
                return new JsonReturnDTO { icon = JsonIconEnum.error.ToString(), message = "Unable to save the information", title = "Error" };
            }
       
        
        
        
        }
        public JsonReturnDTO SaveInterInfor(string UserId, SaveInterInfoDTO model)
        {
            using (CPRS_DatabaseContext db = new CPRS_DatabaseContext())
            {
                using (var trans = db.Database.BeginTransaction())
                {
                    try
                    {
                        var personqualification = db.Qualification
                            .Where(m => m.Person.LoginId == UserId)
                            .OrderByDescending(m => m.Id)
                            .FirstOrDefault();
                        var qualification = new Qualification();
                        if (personqualification == null)
                        {
                            return new JsonReturnDTO { icon = JsonIconEnum.error.ToString(), message = "Unable to save the information", title = "Error" };
                        }
                        else
                        {
                            qualification = personqualification;
                        }
                        UndergraduateQualification undergraduateQualification = new UndergraduateQualification();
                        var inter = db.UndergraduateQualification
                            .Where(m => m.QualificationId == qualification.Id
                                && m.ProgramCat.ProgramLevel.StudyYears == 12)
                            .OrderByDescending(m => m.Id)
                            .FirstOrDefault();
                        if (inter == null)
                        {

                            undergraduateQualification.QualificationId = qualification.Id;
                            undergraduateQualification.BoardId = model.BoardNameID;
                            undergraduateQualification.ProgramCatId = model.CertificateID;
                            undergraduateQualification.InTakeBatchYear = model.BatchYearID;
                            undergraduateQualification.PassingYear = model.PassingYearID;
                            if (model.ObtainedMarks != 0 && model.Totalmarks != 0)
                            {
                                undergraduateQualification.ObtainedMarks = model.ObtainedMarks;
                                undergraduateQualification.TotalMarks = model.Totalmarks;
                            }
                            if (model.Percentage != 0)
                            {
                                undergraduateQualification.Percentage = model.Percentage;
                            }
                            undergraduateQualification.Islocked = false;
                            undergraduateQualification.Status = (short)StatusEnum.Active;
                            undergraduateQualification.IsDone = true;
                            db.UndergraduateQualification.Add(undergraduateQualification);
                        }
                        else
                        {
                            if (inter.Islocked == true)
                            {
                                return new JsonReturnDTO { icon = JsonIconEnum.error.ToString(), message = "your Qualification is locked", title = "Error" };
                            }
                            inter.BoardId = model.BoardNameID;
                            inter.ProgramCatId = model.CertificateID;
                            inter.InTakeBatchYear = model.BatchYearID;
                            inter.PassingYear = model.PassingYearID;
                            if (model.ObtainedMarks != 0 && model.Totalmarks != 0)
                            {
                                inter.ObtainedMarks = model.ObtainedMarks;
                                inter.TotalMarks = model.Totalmarks;
                            }
                            if (model.Percentage != 0)
                            {
                                inter.Percentage = model.Percentage;
                            }
                            inter.Islocked = false;
                            inter.Status = (short)StatusEnum.Active;
                            undergraduateQualification = inter;
                        }
                        db.SaveChanges();
                        var InterDocument = db.UndergraduateDocument
                            .Where(m => m.UndergraduateId == undergraduateQualification.Id
                                && m.Status == (short)StatusEnum.Active)
                            .OrderByDescending(m => m.EntryDate)
                            .ThenByDescending(m => m.Id)
                            .FirstOrDefault();
                        if (InterDocument == null)
                        {
                            if(model.Marksheetfile==null || model.CertificateFile==null)
                            {
                                trans.Rollback();
                                return new JsonReturnDTO { icon = JsonIconEnum.error.ToString(), message = "Please Upload both files", title = "Error" };
                            }
                            UndergraduateDocument document = new UndergraduateDocument
                            {
                                UndergraduateId = undergraduateQualification.Id,
                                MarkSheet = model.Marksheetfile,
                                Certificate = model.CertificateFile,
                                EntryDate = DateTime.Now,
                                Status = (short)StatusEnum.Active
                            };
                            db.UndergraduateDocument.Add(document);
                            db.SaveChanges();
                        }
                        else
                        {
                            if (model.Marksheetfile != null)
                            {
                                InterDocument.MarkSheet = model.Marksheetfile;
                                InterDocument.EntryDate = DateTime.Now;
                                db.SaveChanges();
                            }
                            if (model.CertificateFile != null)
                            {
                                InterDocument.Certificate = model.CertificateFile;
                                InterDocument.EntryDate = DateTime.Now;
                                db.SaveChanges();
                            }                            
                        }
                       
                        trans.Commit();
                        return new JsonReturnDTO { icon = JsonIconEnum.success.ToString(), message = "Data has been saved successfully", title = "Success" };

                    }
                    catch (Exception e)
                    {
                        trans.Rollback();
                        Trace.TraceError("Unable to save intermediate information: {0}", e);
                        return new JsonReturnDTO { icon = JsonIconEnum.error.ToString(), message = "Unable to save the information", title = "Error" };
                    }
                }
            }
        }
        public JsonReturnDTO SaveGraduateInfo(string UserId, SaveGraduationInfoDTO model, SaveGraduateFilesDTO files)
        {
            using (CPRS_DatabaseContext db = new CPRS_DatabaseContext())
            {
                using (var trans = db.Database.BeginTransaction())
                {
                    try
                    {
                        var personqualification = db.Qualification
                            .Where(m => m.Person.LoginId == UserId)
                            .OrderByDescending(m => m.Id)
                            .FirstOrDefault();
                        var qualification = new Qualification();
                        if (personqualification == null)
                        {
                            trans.Rollback();
                            return new JsonReturnDTO { icon = JsonIconEnum.error.ToString(), message = "Unable to save the information", title = "Error"};
                        }
                        else
                        {
                            qualification = personqualification;
                        }
                        var gradinfo = db.GraduateQualification
                            .Where(m => m.QualificationId == qualification.Id
                                && m.Status != (short)StatusEnum.InActive)
                            .OrderByDescending(m => m.Id)
                            .FirstOrDefault();
                        if (gradinfo == null)
                        {
                            trans.Rollback();
                            return new JsonReturnDTO { icon = JsonIconEnum.error.ToString(), message = "Unable to save the information", title = "Error" };
                        }
                        else
                        {
                            if (gradinfo.IsLocked == true)
                            {
                                trans.Rollback();
                                return new JsonReturnDTO { icon = JsonIconEnum.error.ToString(), message = "your Qualification is locked", title = "Error"};
                            }
                            else
                            {
                                gradinfo.TotalCgpa = model.TotalCGPA;
                                gradinfo.ObtainedCgpa = model.ObtainedCGPA;
                                if (model.TicketNumber != null)
                                {
                                    gradinfo.HecticketNumber = model.TicketNumber;
                                }
                                else
                                {
                                    gradinfo.HecticketNumber = null;
                                }
                                gradinfo.IsDone = true;
                                db.SaveChanges();
                                var gradDocument = db.GraduateDocument
                                    .Where(m => m.GraduateId == gradinfo.Id
                                        && m.Status == (short)StatusEnum.Active)
                                    .OrderByDescending(m => m.EntryDate)
                                    .ThenByDescending(m => m.Id)
                                    .FirstOrDefault();
                                if (gradDocument == null)
                                {
                                    if(files.Degree==null || files.Transcript1==null)
                                    {
                                        trans.Rollback();
                                        return new JsonReturnDTO { icon = JsonIconEnum.error.ToString(), message = "Please fill all the Required Files", title = "Error" };
                                    }
                                    GraduateDocument graduateDocument = new GraduateDocument();
                                    graduateDocument.GraduateId = gradinfo.Id;
                                    graduateDocument.Transcript1 = files.Transcript1;
                                    graduateDocument.Degree = files.Degree;
                                    if (files.Transcript2 != null)
                                    {
                                        graduateDocument.Transcript2 = files.Transcript2;
                                    }
                                    graduateDocument.EntryDate = DateTime.Now;
                                    graduateDocument.Status = (short)StatusEnum.Active;
                                    db.GraduateDocument.Add(graduateDocument);
                                }
                                else
                                {                                  
                                    if (files.Transcript1 != null)
                                    {
                                        gradDocument.Transcript1 = files.Transcript1;

                                    }
                                    if (files.Degree != null)
                                    {
                                        gradDocument.Degree = files.Degree;
                                    }
                                    if (files.Transcript2 != null)
                                    {
                                        gradDocument.Transcript2 = files.Transcript2;
                                    }
                                    gradDocument.EntryDate = DateTime.Now;
                                }
                                db.SaveChanges();
                                trans.Commit();
                                return new JsonReturnDTO { icon = JsonIconEnum.success.ToString(), message = "Data has been saved successfully", title = "Success" };
                            }
                        }

                    }
                    catch
                    {
                        trans.Rollback();
                        return new JsonReturnDTO { icon = JsonIconEnum.error.ToString(), message = "Unable to save the information", title = "Error"};
                    }
                }
            }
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
                        var person = db.Person.SingleOrDefault(m => m.LoginId == UserId);
                        if (person != null)
                        {
                            if (person.Islocked == true)
                            {
                                return new JsonReturnDTO { icon = JsonIconEnum.error.ToString(), message = "your Personnal information is locked", title = "Error" };
                            }

                            JobExperience experience;
                            var activeExperience = db.JobExperience
                                .Where(x => x.PersonId == person.Id && x.Status == (short)StatusEnum.Active)
                                .OrderByDescending(x => x.Id)
                                .FirstOrDefault();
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

                                    experience.FYPName = model.FYPProjectName;


                                    experience.CompanyId = 26;

                                    experience.Designation = "UnEmployed";


                                    experience.PersonId = person.Id;



                                    //    experience.IsLocked = true;
                                    experience.Status = (short)StatusEnum.Active;
                                }
                                db.JobExperience.Add(experience);


                            }

                            else
                            {



                                var experienceData = activeExperience;


                                if (experienceData != null)
                                {

                                    if ((bool)model.IsEmployed)
                                    {

                                        if (model.CompanyId != null && model.Experience != 0 && model.MaxSalary != 0 && model.MinSalary != 0 && model.ContactNo != null && model.Designation != null && model.EmploymentTypeId != 0 && model.joiningDate != null)
                                        {

                                            experienceData.Status = (short)StatusEnum.InActive;
                                            db.Entry(experienceData).State = EntityState.Modified;



                                            //JobExperience jobExp = new JobExperience();
                                            experience = new JobExperience();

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


                                            db.JobExperience.Add(experience);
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

                                        experienceData.Status = (short)StatusEnum.InActive;
                                        db.Entry(experienceData).State = EntityState.Modified;

                                        JobExperience jobExperience = new JobExperience();

                                        jobExperience.CompanyId = 26;
                                        jobExperience.PersonId = person.Id;
                                        jobExperience.Status = (short)StatusEnum.Active;
                                        jobExperience.FYPName = model.FYPProjectName;
                                        jobExperience.Designation = "UnEmployed";

                                        db.JobExperience.Add(jobExperience);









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
                        if (qualification.BoardId != null)
                            model.BoardNameID = qualification.BoardId;
                        if (qualification.ProgramCatId != null)
                            model.CertificateID = qualification.ProgramCatId;
                        //if (qualification.InTakeBatchYear != null)
                        //    model.BatchYearID = qualification.InTakeBatchYear;
                        if (qualification.PassingYear != null)
                            model.PassingYearID = (int)qualification.PassingYear;
                        if (qualification.Percentage != null)
                            model.Percentage = (float)qualification.Percentage;
                        if (qualification.TotalMarks != null)
                            model.Totalmarks = (int)qualification.TotalMarks;
                        if (qualification.ObtainedMarks != null)
                            model.ObtainedMarks = (int)qualification.ObtainedMarks;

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
                        if (qualification.BoardId != null)
                            model.BoardNameID = qualification.BoardId;
                        if (qualification.ProgramCatId != null)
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
                        if (qualification.IsDone != null)
                            model.IsDone = (bool)qualification.IsDone;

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
                        if (qualificationDoc.MarkSheet != null)
                            model.MarksheetFile =String.Format("data:image;base64,{0}", Convert.ToBase64String(qualificationDoc.MarkSheet)); 
                        if (qualificationDoc.Certificate != null)
                            model.CertificateFile = String.Format("data:image;base64,{0}", Convert.ToBase64String(qualificationDoc.Certificate));
                        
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


                    var qualification = db.GraduateQualification
                        .AsNoTracking()
                        .Include(m => m.Institute)
                        .Include(m => m.ProgramCat)
                        .Include(m => m.DegreeAwarding)
                        .Where(m => m.Qualification.Person.LoginId == userId
                            && m.ProgramCat.ProgramLevel.StudyYears == 16)
                        .OrderByDescending(m => m.Id)
                        .FirstOrDefault();
                    if (qualification != null)
                    {
                        if (qualification.InstituteId != null)
                        {
                            model.Institute = qualification.Institute?.Name;

                        }

                        //Comment
                        //if(qualification.HecAttestedDegree != true)
                        //{
                        //    model.IsTicketNumberRequired = false;
                        //}
                        //else
                        //{
                        //    model.IsTicketNumberRequired = true;
                        //}
                        model.IsTicketNumberRequired = true;
                        if (qualification.ProgramCatId != null)
                        {
                            //var qual = db.Institute.SingleOrDefault(m => m.Id == qualification.InstituteId);
                            //model.ProgramCat = qual.Name;
                            model.ProgramCat = qualification.ProgramCat.Name;
                        }

                        if (qualification.IsAffiliated != null)
                            model.InstituteType = qualification.IsAffiliated != false ? "Affiliated" : "Campus";

                        if (qualification.DegreeAwardingId != null)
                        {
                            model.DegreeAwardingInstituteName = qualification.DegreeAwarding?.Name;
                        }

                        if (qualification.IntakeBatchYear != null)
                            model.IntakeBatchYear = qualification.IntakeBatchYear.ToString();
                        if (qualification.IntakeBatchSession != null)
                            model.IntakeBatchSession = ((SessionEnum)qualification.IntakeBatchSession).ToString();
                        if (qualification.CompletionYear != null)
                            model.PassingYear = qualification.CompletionYear.ToString();
                        if (qualification.ObtainedCgpa != null)
                            model.ObtainedCGPA = (float)qualification.ObtainedCgpa;
                        if (qualification.TotalCgpa != null)
                            model.TotalCGPA = (float)qualification.TotalCgpa;
                        if (qualification.HecAttestedDegree != null)
                            model.IsAttested = qualification.HecAttestedDegree;
                        if (qualification.HecticketNumber != null)
                            model.TicketNumber = qualification.HecticketNumber;
                        if (qualification.IsDone != null)
                            model.IsDone = (bool)qualification.IsDone;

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
                        if (qualificationDoc.Transcript1 != null)
                            model.Transcript1 = String.Format("data:image/jpg;base64,{0}", Convert.ToBase64String(qualificationDoc.Transcript1));
                        if (qualificationDoc.Transcript2 != null)
                            model.Transcript2 = String.Format("data:image/jpg;base64,{0}", Convert.ToBase64String(qualificationDoc.Transcript2));
                        if (qualificationDoc.Degree != null)
                            model.Degree = String.Format("data:image/jpg;base64,{0}", Convert.ToBase64String(qualificationDoc.Degree));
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
                        //if (qualification.InTakeBatchYear != null)
                        //    model.MatricBatchYear = qualification.InTakeBatchYear.ToString();
                        if (qualification.PassingYear != null)
                            model.MatricPassingYear = qualification.PassingYear.ToString();
                        if (qualification.Percentage != null)
                            model.MatricPercentage = String.Format("{0:.##}", qualification.Percentage).ToString();
                            
                        if (qualification.TotalMarks != null)
                            model.MatricTotalmarks = qualification.TotalMarks.ToString();
                        if (qualification.ObtainedMarks != null)
                            model.MatricObtainedMarks = qualification.ObtainedMarks.ToString();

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
                        .Include(m => m.Institute)
                        .Include(m => m.ProgramCat)
                        .Include(m => m.DegreeAwarding)
                        .Where(m => m.Qualification.Person.LoginId == userId
                            && m.ProgramCat.ProgramLevel.StudyYears == 16)
                        .OrderByDescending(m => m.Id)
                        .FirstOrDefault();
                    if (qualification != null)
                    {


                        if (qualification.InstituteId != null)
                        {
                            //var qual = db.Institute.SingleOrDefault(m => m.Id == qualification.InstituteId);
                            model.Institute = qualification.Institute?.Name;

                        }
                        if (qualification.ProgramCatId != null)
                        {
                            //var qual = db.Institute.SingleOrDefault(m => m.Id == qualification.InstituteId);
                            model.ProgramCat = qualification.ProgramCat?.Name;
                        }
                        if (qualification.IsAffiliated != null)
                            model.InstituteType = qualification.IsAffiliated != false ? "Affiliated" : "Campus";

                        if (qualification.DegreeAwardingId != null)
                        {
                            model.DegreeAwardingInstituteName = qualification.DegreeAwarding?.Name;
                        }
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
                        if (qualification.HecAttestedDegree != null)
                            model.IsAttested = qualification.HecAttestedDegree;
                        if (qualification.HecticketNumber != null)
                            model.TicketNumber = qualification.HecticketNumber;

                    }

                    //var attestedDegree = db.MembershipApplication.Where(m=> m.Person.LoginId == userId).FirstOrDefault();
                    //if(attestedDegree != null )
                    //{
                    //    if (attestedDegree.RegStudId == null || attestedDegree.RegStudId == 0)
                    //    {
                    //        model.IsTicketNumberRequired = true;
                    //    }
                    //    else
                    //    {
                    //        model.IsTicketNumberRequired = false;
                    //    }
                    //}
                    model.IsTicketNumberRequired = true;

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
                        if (qualificationDoc.Transcript1 != null && qualificationDoc.Transcript1.Count() != 0)
                            model.Transcript1 = String.Format("data:image;base64,{0}", Convert.ToBase64String(qualificationDoc.Transcript1));
                        if (qualificationDoc.Transcript2 != null && qualificationDoc.Transcript2.Count() != 0)
                            model.Transcript2Optional = String.Format("data:image;base64,{0}", Convert.ToBase64String(qualificationDoc.Transcript2));
                        if (qualificationDoc.Degree != null && qualificationDoc.Degree.Count() != 0)
                            model.Degree = String.Format("data:image;base64,{0}", Convert.ToBase64String(qualificationDoc.Degree));
                    }

                    return model;

                }
            }
            catch (Exception e)
            {
                Trace.TraceError("Unable to load graduate review information: {0}", e);
                throw;
            }
        }



        // Employment Info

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
                        if (experience.ExperienceInYear != null)
                        {
                        model.Experience= (int)experience.ExperienceInYear;

                        }
                        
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
