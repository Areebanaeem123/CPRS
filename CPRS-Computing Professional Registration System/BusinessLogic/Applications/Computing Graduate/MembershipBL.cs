using DTO.DropDown;
using System;
using System.Collections.Generic;
using System.Data;
using System.Text;
using CPRS_Data_Access_Layer.Models;
using System.Linq;
using ReturnCodes;
using Interfaces.Membership;
using DTO.JsonModel;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;
using Microsoft.EntityFrameworkCore.Storage;
using DTO.Membership;
using CPRS_Business_Logic.Basic_Information;
using CPRS_Computing_Professional_Registration_System.BusinessLogic.Applications.ComputingGraduate;
using DTO.Basic_Information;

namespace CPRS_Business_Logic.Membership
{
    public class MembershipBL : IMembershipBL
    {
        BasicInfoBL basicInfoBL = new BasicInfoBL();
        private readonly QualificationBL qualificationInfoBL;

        public MembershipBL(QualificationBL qualificationInfoBL)
        {
            this.qualificationInfoBL = qualificationInfoBL;
        }

        public List<DropDownList> AllMembershipCategory()
        {
            try
            {
                using (CPRS_DatabaseContext db = new CPRS_DatabaseContext())
                {
                    return db.MembershipCategory.Where(m => m.Status == (short)StatusEnum.Active).Select(n => new DropDownList
                    {
                        Id = n.Id,
                        Name = n.Name
                    }).ToList();
                }
            }
            catch (Exception e)
            {
                return null;
            }

        }
        public short CheckUserMembership(string userId)
        {
            try
            {
                using (CPRS_DatabaseContext db = new CPRS_DatabaseContext())
                {
                    var membership = db.MembershipApplication.FirstOrDefault(m => m.Person.LoginId == userId);
                    if (membership == null)
                    {
                        return (short)MembershipEnum.DonotExist;
                    }
                    else if (membership.Status == (short)MemApplicationStatusEnum.NCEAC_No_Allotment)
                    {
                        return (short)MembershipEnum.RegisteredMembership;
                        
                    }
                    else
                    {
                        return (short)MembershipEnum.ApplyingMembership;
                    }
                }
            }
            catch
            {
                return (short)MembershipEnum.Problem;
            }
        }
        




        public JsonReturnDTO SubmitCompGradApplication(string userId, int memTypeId, bool continueWithCg = false)
        {

            using (CPRS_DatabaseContext db = new CPRS_DatabaseContext())
            {
                using (IDbContextTransaction trans = db.Database.BeginTransaction())
                {
                    try
                    {
                        JsonReturnDTO retModel = new JsonReturnDTO();
                        // check person is exist or not
                        var person = db.Person.SingleOrDefault(m => m.LoginId == userId);
                        if (person != null)
                        {
                            // CNIC or Passport is present or not
                            if (string.IsNullOrWhiteSpace(person.Cnic))
                            {
                                if (string.IsNullOrWhiteSpace(person.PassportNumber))
                                {
                                    retModel = new JsonReturnDTO()
                                    {
                                        icon = JsonIconEnum.error.ToString(),
                                        title = "Unable to submit application!",
                                        message = "Please complete the basic information including CNIC/Passport first and try again."
                                    };
                                    return retModel;
                                }
                            }

                            UndergraduateQualification underGrad10;
                            UndergraduateQualification underGrad12;
                            GraduateQualification gradInfo;

                            // Check for existing membership or applications in other categories
                            var existingMembership = db.MembershipApplication
                                .Where(m => m.PersonId == person.Id
                                    && m.MembershipCatId != (short)MembershipCategoryEnum.Computing_Graduate
                                    && m.Status != (short)MemApplicationStatusEnum.Account_Activation)
                                .FirstOrDefault();

                            if (existingMembership != null)
                            {
                                return new JsonReturnDTO
                                {
                                    icon = JsonIconEnum.error.ToString(),
                                    title = "Unable to submit application!",
                                    message = "You already have an active membership or application in another category. Only one membership request is allowed across Computing Graduate, Professional, Fellow, and Associate."
                                };
                            }

                            var latestCgApplication = db.MembershipApplication
                                .Where(m => m.PersonId == person.Id
                                    && m.MembershipCatId == (short)MembershipCategoryEnum.Computing_Graduate)
                                .OrderByDescending(m => m.CreatedDate)
                                .ThenByDescending(m => m.Id)
                                .Select(m => new { m.Status, m.Islocked })
                                .FirstOrDefault();
                            if (latestCgApplication != null &&
                                (latestCgApplication.Status == (short)MemApplicationStatusEnum.Application_Submission ||
                                 latestCgApplication.Islocked == true))
                            {
                                return new JsonReturnDTO
                                {
                                    icon = JsonIconEnum.error.ToString(),
                                    title = "Application already submitted!",
                                    message = "Your application has already been submitted. You cannot submit it again."
                                };
                            }

                            // FIRST Check membership type is "Computer Graduate" application of "LOGGED-IN USER" which is "pending" state and "unlocked"
                            var membership = db.MembershipApplication
                                .Where(m => m.PersonId == person.Id
                                    && m.MembershipCatId == (short)MembershipCategoryEnum.Computing_Graduate
                                    && m.Islocked != true)
                                .OrderByDescending(m => m.CreatedDate)
                                .ThenByDescending(m => m.Id)
                                .FirstOrDefault();

                            if (membership != null && membership.Status == (short)MemApplicationStatusEnum.Email_Verification)
                            {
                                // Double-submit prevention: check if already in submission or later status
                                if (membership.Islocked == true)
                                {
                                    return new JsonReturnDTO
                                    {
                                        icon = JsonIconEnum.error.ToString(),
                                        title = "Application already submitted!",
                                        message = "Your application has already been submitted. You cannot submit it again."
                                    };
                                }

                                var applicationProgress = qualificationInfoBL.GetCgApplicationProgress(userId);
                                if (applicationProgress.MissingSteps.Count > 0)
                                {
                                    return new JsonReturnDTO
                                    {
                                        icon = JsonIconEnum.error.ToString(),
                                        title = "Unable to submit application!",
                                        message = $"Complete these steps before submitting: {string.Join(", ", applicationProgress.MissingSteps)}."
                                    };
                                }

                                // check all forms data is present Except CNIC and Passport

                                // Basic information check data. (null & "" [empty])
                                if (string.IsNullOrWhiteSpace(person.Name) ||
                                    string.IsNullOrWhiteSpace(person.FatherName) ||
                                    string.IsNullOrWhiteSpace(person.MotherName) ||
                                    person.Dob == null ||
                                    string.IsNullOrWhiteSpace(person.Email) ||
                                    string.IsNullOrWhiteSpace(person.Nationality) ||
                                    string.IsNullOrWhiteSpace(person.PhoneNumber) ||
                                    person.Religion == null ||
                                    person.GenderId == null ||
                                    person.IsPakistani == null)
                                {
                                    retModel = new JsonReturnDTO()
                                    {
                                        icon = JsonIconEnum.error.ToString(),
                                        title = "Unable to submit application!",
                                        message = "Please complete the basic information first and try again."
                                    };
                                    return retModel;
                                }

                                // Mailing Information Check data (0 and null)
                                if (person.MailingAddressId == null || person.MailingAddressId == 0)
                                {
                                    retModel = new JsonReturnDTO()
                                    {
                                        icon = JsonIconEnum.error.ToString(),
                                        title = "Unable to submit application!",
                                        message = "Please complete the mailing information first and try again."
                                    };
                                    return retModel;
                                }


                                // Domicile Information Check data (0 and Null)
                                if (person.DomicileDetailId == null || person.DomicileDetailId == 0)
                                {
                                    retModel = new JsonReturnDTO()
                                    {
                                        icon = JsonIconEnum.error.ToString(),
                                        title = "Unable to submit application!",
                                        message = "Please complete the Domicile information first and try again."
                                    };
                                    return retModel;
                                }

                                // Document Information Check data (null)
                                if (!db.PersonPhoto.Any(m =>
                                        m.PersonId == person.Id && m.Status == (short)StatusEnum.Active) ||
                                    !db.PersonDocument.Any(m =>
                                        m.PersonId == person.Id && m.Status == (short)StatusEnum.Active))
                                {
                                    retModel = new JsonReturnDTO()
                                    {
                                        icon = JsonIconEnum.error.ToString(),
                                        title = "Unable to submit application!",
                                        message = "Please upload profile and CNIC (both sides) Scanned copy first and try again."
                                    };
                                    return retModel;
                                }

                                // Matric Information Check data (null)

                                underGrad10 = db.UndergraduateQualification
                                    .Where(m => m.Qualification.PersonId == person.Id
                                        && m.ProgramCat.ProgramLevel.StudyYears == 10)
                                    .OrderByDescending(m => m.Id)
                                    .FirstOrDefault();

                                if (underGrad10 == null)
                                {
                                    retModel = new JsonReturnDTO()
                                    {
                                        icon = JsonIconEnum.error.ToString(),
                                        title = "Unable to submit application!",
                                        message = "Please enter Matric information first and try again."
                                    };
                                    return retModel;
                                }


                                // Intermediate Information Check data (null)
                                // Can replace element at (0) with first of default

                                underGrad12 = db.UndergraduateQualification
                                    .Where(m => m.Qualification.PersonId == person.Id
                                        && m.ProgramCat.ProgramLevel.StudyYears == 12)
                                    .OrderByDescending(m => m.Id)
                                    .FirstOrDefault();
                                var hasUnderGrad12Document = underGrad12 != null &&
                                    db.UndergraduateDocument.Any(m => m.UndergraduateId == underGrad12.Id
                                        && m.Status == (short)StatusEnum.Active);

                                if (underGrad12 == null || !hasUnderGrad12Document)
                                {
                                    retModel = new JsonReturnDTO()
                                    {
                                        icon = JsonIconEnum.error.ToString(),
                                        title = "Unable to submit application!",
                                        message = "Please enter Intermediate information & upload Scanned copies first and try again."
                                    };
                                    return retModel;
                                }


                                // Graduate Information Check data
                                // Can replace element at (0) with status active/inactive condition
                                // IS attested & ticket no not checked

                                gradInfo = db.GraduateQualification
                                    .Where(m => m.Qualification.PersonId == person.Id
                                        && m.ProgramCat.ProgramLevel.StudyYears == 16)
                                    .OrderByDescending(m => m.Id)
                                    .FirstOrDefault();
                                if (gradInfo == null)
                                {
                                    retModel = new JsonReturnDTO()
                                    {
                                        icon = JsonIconEnum.error.ToString(),
                                        title = "Unable to submit application!",
                                        message = "Please enter graduate information & upload Scanned copies first and try again."
                                    };
                                    return retModel;
                                }
                                else if (gradInfo.InstituteId == 0 || gradInfo.InstituteId == null ||
                                    gradInfo.ProgramCatId == 0 || gradInfo.ProgramCatId == null ||
                                    
                                    gradInfo.IntakeBatchYear == 0 || gradInfo.IntakeBatchYear == null ||
                                    gradInfo.IntakeBatchSession == null ||
                                    gradInfo.CompletionYear == 0 || gradInfo.CompletionYear == null ||
                                    gradInfo.ObtainedCgpa == 0 || gradInfo.ObtainedCgpa == null ||
                                    gradInfo.TotalCgpa == 0 || gradInfo.TotalCgpa == null ||
                                    gradInfo.IsAccreditated == null)
                                {
                                    retModel = new JsonReturnDTO()
                                    {
                                        icon = JsonIconEnum.error.ToString(),
                                        title = "Unable to submit application!",
                                        message = "Please enter graduate information first and try again."
                                    };
                                    return retModel;
                                }
                                //if (gradInfo.HecAttestedDegree == true)
                                //{
                                //    if (gradInfo.HecticketNumber == null || gradInfo.HecticketNumber.Trim() == "")
                                //    {
                                //        retModel = new JsonReturnDTO()
                                //        {
                                //            icon = JsonIconEnum.error.ToString(),
                                //            title = "Unable to submit application!",
                                //            message = "Please enter graduate information with HEC Attested Degree Ticket Number and try again."
                                //        };
                                //        return retModel;
                                //    }
                                //}


                                // Grad Docs Check  
                                var hasCompleteGraduateDocument = db.GraduateDocument.Any(m =>
                                    m.GraduateId == gradInfo.Id &&
                                    m.Status == (short)StatusEnum.Active &&
                                    m.Transcript1 != null &&
                                    m.Degree != null);
                                if (!hasCompleteGraduateDocument)
                                {
                                    retModel = new JsonReturnDTO()
                                    {
                                        icon = JsonIconEnum.error.ToString(),
                                        title = "Unable to submit application!",
                                        message = "Please upload graduate documents scanned copies first and try again."
                                    };
                                    return retModel;
                                }
                                // insert id in Membership under &  Membership grad qualification  table

                                // Under grad qualification
                                var hasMatricLink = db.MemUnderGraduateQualification
                                    .Any(m => m.MembershipId == membership.Id
                                        && m.UnderGraduateId == underGrad10.Id);
                                if (!hasMatricLink)
                                {
                                    MemUnderGraduateQualification memUnderGradQual = new MemUnderGraduateQualification();
                                    memUnderGradQual.MembershipId = membership.Id;
                                    memUnderGradQual.UnderGraduateId = underGrad10.Id;
                                    memUnderGradQual.Status = (int)StatusEnum.Active;
                                    db.MemUnderGraduateQualification.Add(memUnderGradQual);
                                }

                                var hasIntermediateLink = db.MemUnderGraduateQualification
                                    .Any(m => m.MembershipId == membership.Id
                                        && m.UnderGraduateId == underGrad12.Id);
                                if (!hasIntermediateLink)
                                {
                                    db.MemUnderGraduateQualification.Add(new MemUnderGraduateQualification
                                    {
                                        MembershipId = membership.Id,
                                        UnderGraduateId = underGrad12.Id,
                                        Status = (int)StatusEnum.Active
                                    });
                                }

                                var hasGraduateLink = db.MembershipGraduateQualification
                                    .Any(m => m.MembershipApplicationId == membership.Id
                                        && m.GraduateQualificationId == gradInfo.Id);
                                if (!hasGraduateLink)
                                {
                                    db.MembershipGraduateQualification.Add(new MembershipGraduateQualification
                                    {
                                        MembershipApplicationId = membership.Id,
                                        GraduateQualificationId = gradInfo.Id,
                                        Status = (int)StatusEnum.Active
                                    });
                                }

                                var memDuration = db.MemberShipDuration
                                    .Where(m => m.ApplicationId == membership.Id
                                        && m.Status != (short)StatusEnum.InActive)
                                    .OrderByDescending(m => m.EntryDate)
                                    .ThenByDescending(m => m.Id)
                                    .FirstOrDefault();
                                if (memDuration == null)
                                {
                                    MemberShipDuration duration = new MemberShipDuration
                                    {
                                        ApplicationId = membership.Id,
                                        EntryDate = DateTime.Now,
                                        Status = (short)StatusEnum.Pending,
                                        StartDate = DateTime.Now
                                    };
                                    if (memTypeId == (int)MembershipTypeEnum.Life_Time)
                                    {
                                        duration.ExpiryDate = null;
                                        duration.IsLifetime = true;
                                    }
                                    else if (memTypeId == (int)MembershipTypeEnum.Life_Time_Urgent)
                                    {
                                        duration.ExpiryDate = null;
                                        duration.IsLifetime = true;
                                    }
                                    else if(memTypeId==(int)MembershipTypeEnum.One_Year_Urgent)
                                    {
                                        duration.ExpiryDate = DateTime.Now.AddYears(1);
                                        duration.IsLifetime = false;
                                    }
                                    else
                                    {
                                        duration.ExpiryDate = DateTime.Now.AddYears(1);
                                        duration.IsLifetime = false;
                                    }
                                    db.MemberShipDuration.Add(duration);
                                }
                                else
                                {
                                    memDuration.EntryDate = DateTime.Now;
                                    memDuration.StartDate = DateTime.Now;
                                    if (memTypeId == (int)MembershipTypeEnum.Life_Time)
                                    {
                                        memDuration.ExpiryDate = null;  
                                        memDuration.IsLifetime = true;
                                    }
                                    else if (memTypeId == (int)MembershipTypeEnum.Life_Time_Urgent)
                                    {
                                        memDuration.ExpiryDate = null;
                                        memDuration.IsLifetime = true;
                                    }
                                    else if (memTypeId == (int)MembershipTypeEnum.One_Year_Urgent)
                                    {
                                        memDuration.ExpiryDate = DateTime.Now.AddYears(1);
                                        memDuration.IsLifetime = false;
                                    }
                                    else
                                    {
                                        memDuration.ExpiryDate = DateTime.Now.AddYears(1);
                                        memDuration.IsLifetime = false;
                                    }
                                }


                                // Add Urgent or Normal Membership logic

                                if (memTypeId == 4 || memTypeId == 5)
                                {
                                    membership.IsUrgent = true;
                                }
                                else
                                {
                                    membership.IsUrgent = false;
                                }



                                // Employment Information check 


                                if (!db.JobExperience.Any(m =>
                                    m.PersonId == person.Id &&
                                    m.Status == (short)StatusEnum.Active))
                                {
                                    retModel = new JsonReturnDTO()
                                    {
                                        icon = JsonIconEnum.error.ToString(),
                                        title = "Unable to submit application!",
                                        message = "Please complete the Employment information first and try again."
                                    };
                                    return retModel;
                                }

                                // Check if eligible for CP (experience >= 5 years) - only if not continuing with CG
                                if (!continueWithCg)
                                {
                                    var activeEmployment = db.JobExperience
                                        .Where(m => m.PersonId == person.Id && m.Status == (short)StatusEnum.Active)
                                        .OrderByDescending(m => m.Id)
                                        .FirstOrDefault();

                                    if (activeEmployment != null && activeEmployment.ExperienceInYear >= 5)
                                    {
                                        return new JsonReturnDTO()
                                        {
                                            icon = JsonIconEnum.warning.ToString(),
                                            title = "You are eligible for CP!",
                                            message = "You have 5 or more years of relevant computing experience. You are eligible to apply for Computing Professional membership. Click 'Apply for CP' to proceed, or 'Continue with CG' to submit as Computing Graduate.",
                                            isCpEligible = true
                                        };
                                    }
                                }




                                // lock all forms

                                person.Islocked = true;
                                db.Entry(person).State = EntityState.Modified;

                                underGrad10.Islocked = true;
                                db.Entry(underGrad10).State = EntityState.Modified;

                                underGrad12.Islocked = true;
                                db.Entry(underGrad12).State = EntityState.Modified;

                                gradInfo.IsLocked = true;
                                //db.Entry(gradInfo).State = EntityState.Modified;


                                // employment lock
                                var employment = db.JobExperience
                                    .Where(m => m.PersonId == person.Id
                                        && m.Status == (short)StatusEnum.Active)
                                    .OrderByDescending(m => m.Id)
                                    .FirstOrDefault();
                                if (employment == null)
                                {
                                    throw new InvalidOperationException("The active employment record is missing.");
                                }
                                employment.IsLocked = true;


                                // lock membership
                                membership.Status = (int)MemApplicationStatusEnum.Application_Submission;
                                membership.Islocked = true;
                                var now = DateTime.Now;
                                var submissionRows = db.MemChangeSet
                                    .Where(m => m.ApplicationId == membership.Id
                                        && m.MemStatus.StatusNavigation.EnumId == (int)MemApplicationStatusEnum.Application_Submission
                                        && m.IsLatest == true)
                                    .OrderByDescending(m => m.Id)
                                    .ToList();
                                var changeSet = submissionRows.FirstOrDefault();
                                foreach (var duplicate in submissionRows.Skip(1))
                                {
                                    duplicate.IsLatest = false;
                                }

                                if (changeSet == null)
                                {
                                    var submissionStatusId = db.MembershipStatusLevel
                                        .Where(m => m.MembershipCatId == membership.MembershipCatId
                                            && m.StatusNavigation.EnumId == (int)MemApplicationStatusEnum.Application_Submission)
                                        .OrderBy(m => m.Id)
                                        .Select(m => m.Id)
                                        .FirstOrDefault();
                                    if (submissionStatusId == 0)
                                    {
                                        throw new InvalidOperationException("The application-submission status is not configured.");
                                    }

                                    changeSet = new MemChangeSet
                                    {
                                        ApplicationId = membership.Id,
                                        MemStatusId = submissionStatusId,
                                        IsLatest = true
                                    };
                                    db.MemChangeSet.Add(changeSet);
                                }

                                changeSet.EntryDate = now;
                                changeSet.Status = (short)StatusEnum.Active;

                                var verificationRows = db.MemChangeSet
                                    .Where(m => m.ApplicationId == membership.Id
                                        && m.MemStatus.StatusNavigation.EnumId == (int)MemApplicationStatusEnum.Application_Verification
                                        && m.IsLatest == true)
                                    .OrderByDescending(m => m.Id)
                                    .ToList();
                                var pendingVerification = verificationRows
                                    .FirstOrDefault(m => m.Status == (short)StatusEnum.Pending);
                                foreach (var row in verificationRows)
                                {
                                    if (row != pendingVerification)
                                    {
                                        row.IsLatest = false;
                                    }
                                }

                                if (pendingVerification == null)
                                {
                                    var verificationStatusId = db.MembershipStatusLevel
                                        .Where(m => m.MembershipCatId == membership.MembershipCatId
                                            && m.StatusNavigation.EnumId == (int)MemApplicationStatusEnum.Application_Verification)
                                        .OrderBy(m => m.Id)
                                        .Select(m => m.Id)
                                        .FirstOrDefault();
                                    if (verificationStatusId == 0)
                                    {
                                        throw new InvalidOperationException("The application-verification status is not configured.");
                                    }

                                    db.MemChangeSet.Add(new MemChangeSet
                                    {
                                        ApplicationId = membership.Id,
                                        MemStatusId = verificationStatusId,
                                        Status = (short)StatusEnum.Pending,
                                        IsLatest = true,
                                        EntryDate = now
                                    });
                                }
                                else if (!pendingVerification.EntryDate.HasValue)
                                {
                                    pendingVerification.EntryDate = now;
                                }

                                db.SaveChanges();
                                trans.Commit();
                                retModel = new JsonReturnDTO()
                                {
                                    icon = JsonIconEnum.success.ToString(),
                                    title = "Submitted!",
                                    message = "Application Submitted Successfully!"
                                };
                                // transction commit              
                                return retModel;
                            }
                            else
                            {
                                // transection rollback
                                trans.Rollback();
                                retModel = new JsonReturnDTO()
                                {
                                    icon = JsonIconEnum.error.ToString(),
                                    title = "Unable to submit application!",
                                    message = "Unable to submit the data. Please create Computer Graduate membership application first and try again."
                                };
                                return retModel;
                            }


                        }
                        else
                        {
                            // transection rollback
                            trans.Rollback();

                            JsonReturnDTO model = new JsonReturnDTO()
                            {
                                icon = JsonIconEnum.error.ToString(),
                                title = "Unable to submit application!",
                                message = "Unable to submit the data. Please check the entered data and try again."
                            };

                            return model;
                        }

                    }
                    catch (Exception e)
                    {
                        // Transection roll back
                        trans.Rollback();

                        Console.Error.WriteLine(e);
                        JsonReturnDTO model = new JsonReturnDTO()
                        {
                            icon = JsonIconEnum.error.ToString(),
                            title = "Unable to submit application!",
                            message = "Unable to save the data. Please check information is correct and try again."
                        };
                        return model;
                    }
                }

            }

        }

        public GetCompGradInfoDTO GetCompGradApplicationData(string userId)
        {
            GetCompGradInfoDTO retModel = new GetCompGradInfoDTO();
            try
            {
                using (CPRS_DatabaseContext db = new CPRS_DatabaseContext())
                {


                    //retModel.basicinfo = basicInfoBL.GetBasicInfo(userId);
                    var person = db.Person
                        .AsNoTracking()
                        .Include(m => m.MailingAddress)
                        .Include(m => m.DomicileDetail)
                        .Include(m => m.PersonDocument
                            .Where(document => document.Status == (short)StatusEnum.Active)
                            .OrderByDescending(document => document.EntryDate)
                            .ThenByDescending(document => document.Id)
                            .Take(1))
                        .Include(m => m.PersonPhoto
                            .Where(photo => photo.Status == (short)StatusEnum.Active)
                            .OrderByDescending(photo => photo.EntryDate)
                            .ThenByDescending(photo => photo.Id)
                            .Take(1))
                        .Include(m => m.Qualification)
                            .ThenInclude(m => m.UndergraduateQualification)
                                .ThenInclude(m => m.ProgramCat)
                                    .ThenInclude(m => m.ProgramLevel)
                        .Include(m => m.Qualification)
                            .ThenInclude(m => m.UndergraduateQualification)
                                .ThenInclude(m => m.UndergraduateDocument
                                    .Where(document => document.Status == (short)StatusEnum.Active)
                                    .OrderByDescending(document => document.EntryDate)
                                    .ThenByDescending(document => document.Id)
                                    .Take(1))
                        .Include(m => m.Qualification)
                            .ThenInclude(m => m.GraduateQualification)
                                .ThenInclude(m => m.ProgramCat)
                                    .ThenInclude(m => m.ProgramLevel)
                        .Include(m => m.Qualification)
                            .ThenInclude(m => m.GraduateQualification)
                                .ThenInclude(m => m.Institute)
                        .Include(m => m.Qualification)
                            .ThenInclude(m => m.GraduateQualification)
                                .ThenInclude(m => m.DegreeAwarding)
                        .Include(m => m.Qualification)
                            .ThenInclude(m => m.GraduateQualification)
                                .ThenInclude(m => m.GraduateDocument
                                    .Where(document => document.Status == (short)StatusEnum.Active)
                                    .OrderByDescending(document => document.EntryDate)
                                    .ThenByDescending(document => document.Id)
                                    .Take(1))
                        .Include(m => m.JobExperience
                            .Where(experience => experience.Status == (short)StatusEnum.Active)
                            .OrderByDescending(experience => experience.Id)
                            .Take(1))
                        .AsSplitQuery()
                        .SingleOrDefault(m => m.LoginId == userId);
                    if (person != null)
                    {
                        retModel.basicinfo.ApplicantName = person.Name;
                        retModel.basicinfo.FatherName = person.FatherName;
                        retModel.basicinfo.MotherName = person.MotherName;

                        if (person.Cnic != null)
                        {
                            retModel.basicinfo.CNIC = person.Cnic;
                        }
                        else
                        {
                            retModel.basicinfo.CNIC = person.PassportNumber;
                        }

                        if (person.Dob != null)
                            retModel.basicinfo.DOB = person.Dob;
                        retModel.basicinfo.Email = person.Email;
                        retModel.basicinfo.NationalityID = person.Nationality;
                        retModel.basicinfo.PhoneNumber = person.PhoneNumber;
                        if (person.Religion != null)
                            retModel.basicinfo.ReligionID = (short)person.Religion;
                        if (person.GenderId != null)
                            retModel.basicinfo.GenderID = (short)person.GenderId;
                        if (person.IsPakistani != null)
                            retModel.basicinfo.IsPakistani = (bool)person.IsPakistani;
                        if (person.IsDone != null)
                            retModel.basicinfo.IsDone = (bool)person.IsDone;
                        //retModel.mailinginfo = basicInfoBL.GetMailingInfo(userId);
                        if (person.MailingAddressId != null)
                        {
                            retModel.mailinginfo.Address = person.MailingAddress.Address1;
                            if (person.MailingAddress.CityId != null)
                                retModel.mailinginfo.CityID = (int)person.MailingAddress.CityId;
                            if (person.MailingAddress.DistrictId != null)
                                retModel.mailinginfo.DistrictID = (int)person.MailingAddress.DistrictId;
                            if (person.MailingAddress.RegionId != null)
                                retModel.mailinginfo.ProvinceID = (int)person.MailingAddress.RegionId;
                            if (person.MailingAddress.CountryId != null)
                                retModel.mailinginfo.CountryID = (int)person.MailingAddress.CountryId;
                            if (person.MailingAddress.IsDone != null)
                                retModel.mailinginfo.IsDone = (bool)person.MailingAddress.IsDone;
                            // is Pakistani in controller
                        }
                        //retModel.domicileinfo = basicInfoBL.GetDomicileInfo(userId);
                        if (person.DomicileDetailId != null)
                        {
                            retModel.domicileinfo.PermanentAddress = person.DomicileDetail.Address1;
                            if (person.DomicileDetail.CityId != null)
                                retModel.domicileinfo.CityID = (int)person.DomicileDetail.CityId;
                            if (person.DomicileDetail.DistrictId != null)
                                retModel.domicileinfo.DistrictID = (int)person.DomicileDetail.DistrictId;
                            if (person.DomicileDetail.RegionId != null)
                                retModel.domicileinfo.DomicileProvinceID = (int)person.DomicileDetail.RegionId;
                            if (person.DomicileDetail.CountryId != null)
                                retModel.domicileinfo.CountryID = (int)person.DomicileDetail.CountryId;
                            if (person.DomicileDetail.IsDone != null)
                                retModel.domicileinfo.IsDone = (bool)person.DomicileDetail.IsDone;
                            // is Pakistani in controller
                        }
                        //retModel.documentinfo = basicInfoBL.GetUploadDocument(userId);
                        // CNIC Check
                        var personDocument = person.PersonDocument
                            .Where(document => document.Status == (short)StatusEnum.Active)
                            .OrderByDescending(document => document.EntryDate)
                            .ThenByDescending(document => document.Id)
                            .FirstOrDefault();
                        if (personDocument != null)
                        {
                            
                            if (personDocument.CnicFront != null)
                                retModel.documentinfo.CNICFrontSide = String.Format("data:image/jpg;base64,{0}", Convert.ToBase64String(personDocument.CnicFront));
                            if (personDocument.CnicBack != null)
                                retModel.documentinfo.CNICBackSide = String.Format("data:image;base64,{0}", Convert.ToBase64String(personDocument.CnicBack));
                            if (personDocument.IsDone != null)
                                retModel.documentinfo.IsDone = (bool)personDocument.IsDone;
                        }
                        // Person Profile Picture
                        var personPhoto = person.PersonPhoto
                            .Where(photo => photo.Status == (short)StatusEnum.Active)
                            .OrderByDescending(photo => photo.EntryDate)
                            .ThenByDescending(photo => photo.Id)
                            .FirstOrDefault();
                        if (personPhoto != null)
                        {
                            if (personPhoto.Photo != null)
                                retModel.documentinfo.ProfilePhoto = String.Format("data:image;base64,{0}", Convert.ToBase64String(personPhoto.Photo));
                        }
                        //retModel.matricinfo = qualificationInfoBL.GetMatricInfo(userId);
                        var personQualification = person.Qualification
                            .OrderBy(qualificationRecord => qualificationRecord.Id)
                            .FirstOrDefault();
                        if (personQualification == null)
                        {
                            throw new InvalidOperationException("The applicant qualification record is missing.");
                        }

                        var qualification = personQualification.UndergraduateQualification
                            .Where(m => m.ProgramCat.ProgramLevel.StudyYears == 10)
                            .OrderByDescending(m => m.Id)
                            .FirstOrDefault();
                        if (qualification != null)
                        {
                            if (qualification.BoardId != null )
                                retModel.matricinfo.BoardNameID = qualification.BoardId;
                            if (qualification.ProgramCatId != null)
                                retModel.matricinfo.CertificateID = qualification.ProgramCatId;
                            //if (qualification.InTakeBatchYear != null)
                            //    model.BatchYearID = qualification.InTakeBatchYear;
                            if (qualification.PassingYear != null)
                                retModel.matricinfo.PassingYearID = (int)qualification.PassingYear;
                            if (qualification.Percentage != null)
                                retModel.matricinfo.Percentage = (float)qualification.Percentage;
                            if (qualification.TotalMarks != null)
                                retModel.matricinfo.Totalmarks = (int)qualification.TotalMarks;
                            if (qualification.ObtainedMarks != null)
                                retModel.matricinfo.ObtainedMarks = (int)qualification.ObtainedMarks;
                            if (qualification.IsDone != null)
                                retModel.matricinfo.IsDone = (bool)qualification.IsDone;
                        }
                        //retModel.intermitiateinfo = qualificationInfoBL.GetInterInfo(userId);
                        qualification = personQualification.UndergraduateQualification
                            .Where(m => m.ProgramCat.ProgramLevel.StudyYears == 12)
                            .OrderByDescending(m => m.Id)
                            .FirstOrDefault();
                        if (qualification != null)
                        {
                            if (qualification.BoardId != null)
                                retModel.intermitiateinfo.BoardNameID = qualification.BoardId;
                            if (qualification.ProgramCatId != null)
                                retModel.intermitiateinfo.CertificateID = qualification.ProgramCatId;
                            if (qualification.InTakeBatchYear != null)
                                retModel.intermitiateinfo.BatchYearID = (int)qualification.InTakeBatchYear;
                            if (qualification.PassingYear != null)
                                retModel.intermitiateinfo.PassingYearID = (int)qualification.PassingYear;
                            if (qualification.Percentage != null)
                                retModel.intermitiateinfo.Percentage = (float)qualification.Percentage;
                            if (qualification.TotalMarks != null)
                                retModel.intermitiateinfo.Totalmarks = (int)qualification.TotalMarks;
                            if (qualification.ObtainedMarks != null)
                                retModel.intermitiateinfo.ObtainedMarks = (int)qualification.ObtainedMarks;
                            if (qualification.IsDone != null)
                                retModel.intermitiateinfo.IsDone = (bool)qualification.IsDone;
                            var qualificationDoc = qualification.UndergraduateDocument
                                .Where(document => document.Status == (short)StatusEnum.Active)
                                .OrderByDescending(document => document.EntryDate)
                                .ThenByDescending(document => document.Id)
                                .FirstOrDefault();
                            if (qualificationDoc != null)
                            {
                                if (qualificationDoc.MarkSheet != null)
                                    retModel.intermitiateinfo.MarksheetFile = String.Format("data:image;base64,{0}", Convert.ToBase64String(qualificationDoc.MarkSheet));
                                if (qualificationDoc.Certificate != null)
                                    retModel.intermitiateinfo.CertificateFile = String.Format("data:image;base64,{0}", Convert.ToBase64String(qualificationDoc.Certificate));

                            }

                        }


                       





                        //retModel.graduationinfo = qualificationInfoBL.GetGraduateInfo(userId);
                        var gradauteQualification = personQualification.GraduateQualification
                            .Where(m => m.ProgramCat.ProgramLevel.StudyYears == 16)
                            .OrderByDescending(m => m.Id)
                            .FirstOrDefault();
                        if (gradauteQualification != null)
                        {
                            if (gradauteQualification.InstituteId != null)
                            {
                                retModel.graduationinfo.Institute = gradauteQualification.Institute.Name;

                            }


                            //if (gradauteQualification.HecAttestedDegree != true)
                            //{
                            //    retModel.graduationinfo.IsTicketNumberRequired = false;
                            //}
                            //else
                            //{
                            //    retModel.graduationinfo.IsTicketNumberRequired = true;
                            //}
                            retModel.graduationinfo.IsTicketNumberRequired = true;

                            if (gradauteQualification.ProgramCatId != null)
                            {
                                //var qual = db.Institute.SingleOrDefault(m => m.Id == qualification.InstituteId);
                                //model.ProgramCat = qual.Name;
                                retModel.graduationinfo.ProgramCat = gradauteQualification.ProgramCat.Name;
                            }

                            if (gradauteQualification.IsAffiliated != null)
                                retModel.graduationinfo.InstituteType = gradauteQualification.IsAffiliated != false ? "Affiliated" : "Campus";

                            if (gradauteQualification.DegreeAwardingId != null)
                            {
                                retModel.graduationinfo.DegreeAwardingInstituteName = gradauteQualification.DegreeAwarding.Name;
                            }

                            if (gradauteQualification.IntakeBatchYear != null)
                                retModel.graduationinfo.IntakeBatchYear = gradauteQualification.IntakeBatchYear.ToString();
                            if (gradauteQualification.IntakeBatchSession != null)
                                retModel.graduationinfo.IntakeBatchSession = ((SessionEnum)gradauteQualification.IntakeBatchSession).ToString();
                            if (gradauteQualification.CompletionYear != null)
                                retModel.graduationinfo.PassingYear = gradauteQualification.CompletionYear.ToString();
                            if (gradauteQualification.ObtainedCgpa != null)
                                retModel.graduationinfo.ObtainedCGPA = (float)gradauteQualification.ObtainedCgpa;
                            if (gradauteQualification.TotalCgpa != null)
                                retModel.graduationinfo.TotalCGPA = (float)gradauteQualification.TotalCgpa;
                            if (gradauteQualification.HecAttestedDegree != null)
                                retModel.graduationinfo.IsAttested = gradauteQualification.HecAttestedDegree;
                            if (gradauteQualification.HecticketNumber != null)
                                retModel.graduationinfo.TicketNumber = gradauteQualification.HecticketNumber;
                            if (gradauteQualification.IsDone != null)
                                retModel.graduationinfo.IsDone = (bool)gradauteQualification.IsDone;
                            var graduateDocument = gradauteQualification.GraduateDocument
                                .Where(document => document.Status == (short)StatusEnum.Active)
                                .OrderByDescending(document => document.EntryDate)
                                .ThenByDescending(document => document.Id)
                                .FirstOrDefault();
                            if (graduateDocument != null)
                            {
                                if (graduateDocument.Transcript1 != null)
                                    retModel.graduationinfo.Transcript1 = String.Format("data:image/jpg;base64,{0}", Convert.ToBase64String(graduateDocument.Transcript1));
                                if (graduateDocument.Transcript2 != null)
                                    retModel.graduationinfo.Transcript2 = String.Format("data:image/jpg;base64,{0}", Convert.ToBase64String(graduateDocument.Transcript2));
                                if (graduateDocument.Degree != null)
                                    retModel.graduationinfo.Degree = String.Format("data:image/jpg;base64,{0}", Convert.ToBase64String(graduateDocument.Degree));
                            }
                        }





                       
                        retModel.applicationStatus = GetApplicationStatusForCG(userId);





                        // return model for Employment info

                        var experience = person.JobExperience
                            .Where(x => x.Status == (short)StatusEnum.Active)
                            .OrderByDescending(x => x.Id)
                            .FirstOrDefault();

               //         var experience = db.JobExperience.Where(x => x.Status == 1 && x.Person.Id==person.Id).FirstOrDefault();


                        if (experience != null)
                        {
                            if (experience.ExperienceInYear != null)
                                retModel.employmentInfo.Experience = (int)experience.ExperienceInYear;
                            if (experience.CompanyId != null)
                                retModel.employmentInfo.CompanyId = (int)experience.CompanyId;
                            if (experience.Designation != null)
                                retModel.employmentInfo.Designation = experience.Designation;
                            if (experience.ContactNo != null)
                                retModel.employmentInfo.ContactNo = experience.ContactNo;
                            if (experience.ContractTypeId != null)
                                retModel.employmentInfo.EmploymentTypeId = (int)experience.ContractTypeId;
                            if (experience.FYPName != null)
                                retModel.employmentInfo.FYPProjectName = experience.FYPName;
                            if (experience.OtherCompanyName != null)
                                retModel.employmentInfo.OtherCompanyName = experience.OtherCompanyName;
                            if (experience.StartDate != null)
                                retModel.employmentInfo.joiningDate = (DateTime)experience.StartDate;
                            if (experience.Enddate != null)
                                retModel.employmentInfo.leavingDate = (DateTime)experience.Enddate;
                            if (experience.MaxSalary != null)
                                retModel.employmentInfo.MaxSalary = (int)experience.MaxSalary;
                            if (experience.MinSalary != null)
                                retModel.employmentInfo.MinSalary = (int)experience.MinSalary;
                            if (experience.FYPName == null)
                            {
                                retModel.employmentInfo.IsEmployed = true;
                            }
                            else
                            {
                                retModel.employmentInfo.IsEmployed = false;
                            }

                            if (experience != null)
                            {
                                retModel.employmentInfo.IsDone = true;

                            }
                            else
                            {

                            }



                        }
                        else
                        {
                            retModel.employmentInfo.IsEmployed = null;
                            retModel.employmentInfo.leavingDate = null;
                            retModel.employmentInfo.joiningDate = null;
                        }


                        //retModel.graduationdoc = qualificationInfoBL.GetGraduateDoc(userId);
                    }
                    return retModel;

                }
            }
            catch (Exception e)
            {
                Trace.TraceError("Unable to load the computing-graduate application data: {0}", e);
                throw;
            }
        }

        public ReviewApplicationDTO GetReviewApplication(string userId)
        {
            ReviewApplicationDTO retModel = new ReviewApplicationDTO();
            try
            {
                using (CPRS_DatabaseContext db = new CPRS_DatabaseContext())
                {

                    // Basic info
                    var model = basicInfoBL.GetReviewBasicInfo(userId);
                    retModel = model;

                    // Mailing info
                    model = basicInfoBL.GetReviewMailingInfo(userId);
                    retModel.Address = model.Address;
                    retModel.City = model.City;
                    retModel.District = model.District;
                    retModel.Province = model.Province;
                    retModel.Country = model.Country;
                    retModel.IsPakistani = model.IsPakistani;

                    //Domicile info 
                    model = basicInfoBL.GetReviewDomicileInfo(userId);
                    retModel.PermanentAddress = model.PermanentAddress;
                    retModel.DomicileCity = model.DomicileCity;
                    retModel.DomicileDistrict = model.DomicileDistrict;
                    retModel.DomicileProvince = model.DomicileProvince;
                    retModel.DomicileCountry = model.DomicileCountry;

                    // document info
                    model = basicInfoBL.GetReviewUploadDocument(userId);
                    retModel.ProfilePhoto = model.ProfilePhoto;
                    retModel.CNICFrontSide = model.CNICFrontSide;
                    retModel.CNICBackSide = model.CNICBackSide;

                    // matric info
                    model = qualificationInfoBL.GetReviewMatricInfo(userId);
                    retModel.MatricBoardName = model.MatricBoardName;
                    retModel.MatricCertificate = model.MatricCertificate;
                    retModel.MatricBatchYear = model.MatricBatchYear;
                    retModel.MatricPassingYear = model.MatricPassingYear;
                    retModel.MatricPercentage = model.MatricPercentage;
                    retModel.MatricTotalmarks = model.MatricTotalmarks;
                    retModel.MatricObtainedMarks = model.MatricObtainedMarks;
                    retModel.MatricMarksheetDocument = model.MatricMarksheetDocument;
                    retModel.MatricCertificateDocument = model.MatricCertificateDocument;

                    // inter info
                    model = qualificationInfoBL.GetReviewInterInfo(userId);
                    retModel.InterBoardName = model.InterBoardName;
                    retModel.InterCertificate = model.InterCertificate;
                    retModel.InterBatchYear = model.InterBatchYear;
                    retModel.InterPassingYear = model.InterPassingYear;
                    retModel.InterPercentage = model.InterPercentage;
                    retModel.InterMarksheet = model.InterMarksheet;
                    retModel.IntermediateCertificate = model.IntermediateCertificate;
                    retModel.InterTotalmarks = model.InterTotalmarks;
                    retModel.InterObtainedMarks = model.InterObtainedMarks;



                    // Employment 
                    
                    model=qualificationInfoBL.GetEmploymentInfo(userId);
                    retModel.FYPProjectName = model.FYPProjectName;
                    retModel.EmploymentTypeId = model.EmploymentTypeId;
                    retModel.EmploymentType = model.EmploymentType;
                    retModel.MinSalary = model.MinSalary;
                    retModel.MaxSalary = model.MaxSalary;
                    retModel.Designation = model.Designation;
                    retModel.ContactNo = model.ContactNo;
                    retModel.CompanyId = model.CompanyId;
                    retModel.CompanyName = model.CompanyName;
                    retModel.OtherCompanyName = model.OtherCompanyName;
                    retModel.Experience = model.Experience;

                    if (model.FYPProjectName == null)
                    {
                    retModel.IsEmployed = true;

                    }
                    else
                    {
                        retModel.IsEmployed = false;
                    }








                    // Grad info
                    model = qualificationInfoBL.GetReviewGraduateInfo(userId);
                    retModel.Institute = model.Institute;
                    retModel.ProgramCat = model.ProgramCat;
                    if (model.InstituteType != null)
                        retModel.InstituteType = model.InstituteType;
                    if(model.DegreeAwardingInstituteName != null)
                        retModel.DegreeAwardingInstituteName = model.DegreeAwardingInstituteName;
                    retModel.IntakeBatchYear = model.IntakeBatchYear;
                    retModel.IntakeBatchSession = model.IntakeBatchSession;
                    retModel.PassingYear = model.PassingYear;
                    retModel.CGPA = model.CGPA;
                    retModel.TotalCGPA = model.TotalCGPA;
                    retModel.Transcript1 = model.Transcript1;
                    retModel.Transcript2Optional = model.Transcript2Optional;
                    retModel.Degree = model.Degree;
                    retModel.IsAttested = model.IsAttested;
                    retModel.IsTicketNumberRequired = model.IsTicketNumberRequired;
                    retModel.TicketNumber = model.TicketNumber;
                    retModel.IsAccredited = model.IsAccredited;

                    return retModel;

                }
            }
            catch (Exception e)
            {
                Trace.TraceError("Unable to load application review data: {0}", e);
                throw;
            }
        }

        public ApplicationStatusDTO GetApplicationStatusForCG(string userId)
        {
            using (CPRS_DatabaseContext db = new CPRS_DatabaseContext())
            {
                var applicationId = db.MembershipApplication
                    .AsNoTracking()
                    .Where(m => m.Person.LoginId == userId)
                    .OrderByDescending(m => m.CreatedDate)
                    .ThenByDescending(m => m.Id)
                    .Select(m => (int?)m.Id)
                    .FirstOrDefault();
                if (!applicationId.HasValue)
                {
                    return null;
                }

                var applicationStatus = new ApplicationStatusDTO();
                var bankDetailId = db.BankDetails
                    .AsNoTracking()
                    .Where(m => m.ApplicationId == applicationId.Value
                        && m.Status != (short)StatusEnum.InActive)
                    .OrderByDescending(m => m.EntryDate)
                    .ThenByDescending(m => m.Id)
                    .Select(m => (int?)m.Id)
                    .FirstOrDefault();
                applicationStatus.BankDetailId = bankDetailId.GetValueOrDefault();

                var latestStatuses = db.MemChangeSet
                    .AsNoTracking()
                    .Include(m => m.MemStatus)
                        .ThenInclude(m => m.StatusNavigation)
                    .Where(m => m.ApplicationId == applicationId.Value && m.IsLatest == true)
                    .ToList()
                    .GroupBy(m => m.MemStatus.StatusNavigation.EnumId)
                    .ToDictionary(
                        group => group.Key,
                        group => group
                            .OrderByDescending(m => m.EntryDate)
                            .ThenByDescending(m => m.Id)
                            .First());

                foreach (var status in latestStatuses)
                {
                    switch ((MemApplicationStatusEnum)status.Key)
                    {
                        case MemApplicationStatusEnum.Account_Activation:
                            applicationStatus.AccountActivation = status.Value.Status;
                            break;
                        case MemApplicationStatusEnum.Email_Verification:
                            applicationStatus.EmailVerification = status.Value.Status;
                            break;
                        case MemApplicationStatusEnum.Application_Submission:
                            applicationStatus.ApplicationSubmission = status.Value.Status;
                            break;
                        case MemApplicationStatusEnum.Application_Verification:
                            applicationStatus.ApplicationVerification = status.Value.Status;
                            applicationStatus.ApplicationVerificationMessage = status.Value.Comment ?? string.Empty;
                            break;
                        case MemApplicationStatusEnum.FeeChallan_Submission:
                            applicationStatus.FeeSubmission = status.Value.Status;
                            break;
                        case MemApplicationStatusEnum.Fee_Verification:
                            applicationStatus.FeeVerification = status.Value.Status;
                            applicationStatus.FeeVerficationMessage = status.Value.Comment ?? string.Empty;
                            break;
                        case MemApplicationStatusEnum.NCEAC_No_Allotment:
                            applicationStatus.NoAllotment = status.Value.Status;
                            applicationStatus.NoAllotmentMessage = status.Value.Comment ?? string.Empty;
                            break;
                    }
                }

                return applicationStatus;
            }
        }

        public CgOverviewTimelineDTO? GetCgOverviewTimeline(string userId)
        {
            using (CPRS_DatabaseContext db = new CPRS_DatabaseContext())
            {
                var application = db.MembershipApplication
                    .AsNoTracking()
                    .Where(m => m.Person.LoginId == userId
                        && m.MembershipCatId == (short)MembershipCategoryEnum.Computing_Graduate)
                    .OrderByDescending(m => m.CreatedDate)
                    .ThenByDescending(m => m.Id)
                    .Select(m => new { m.Id, m.Status })
                    .FirstOrDefault();

                if (application == null)
                {
                    return null;
                }

                var verification = db.MemChangeSet
                    .AsNoTracking()
                    .Where(m => m.ApplicationId == application.Id
                        && m.MemStatus.StatusNavigation.EnumId == (int)MemApplicationStatusEnum.Application_Verification
                        && m.IsLatest == true)
                    .OrderByDescending(m => m.EntryDate)
                    .ThenByDescending(m => m.Id)
                    .Select(m => new
                    {
                        m.Status,
                        Comment = m.Status == (short)StatusEnum.Rejected ? m.Comment : null
                    })
                    .FirstOrDefault();

                return new CgOverviewTimelineDTO
                {
                    ApplicationStatus = application.Status,
                    VerificationStatus = verification?.Status,
                    VerificationComment = verification?.Comment
                };
            }
        }

        public CgFeeChallanDTO? GetCgFeeChallan(string userId)
        {
            using (CPRS_DatabaseContext db = new CPRS_DatabaseContext())
            {
                var application = db.MembershipApplication
                    .AsNoTracking()
                    .Where(m => m.Person.LoginId == userId
                        && m.MembershipCatId == (short)MembershipCategoryEnum.Computing_Graduate)
                    .OrderByDescending(m => m.CreatedDate)
                    .ThenByDescending(m => m.Id)
                    .Select(m => new
                    {
                        m.Id,
                        m.Status,
                        ApplicantName = m.Person.Name,
                        Cnic = m.Person.Cnic,
                        PassportNumber = m.Person.PassportNumber,
                        MembershipType = m.MembershipCat.Name
                    })
                    .FirstOrDefault();

                if (application == null ||
                    (application.Status != (short)MemApplicationStatusEnum.Application_Verification &&
                     application.Status != (short)MemApplicationStatusEnum.FeeChallan_Submission))
                {
                    return null;
                }

                var verificationStatus = db.MemChangeSet
                    .AsNoTracking()
                    .Where(m => m.ApplicationId == application.Id
                        && m.MemStatus.StatusNavigation.EnumId == (int)MemApplicationStatusEnum.Application_Verification
                        && m.IsLatest == true)
                    .OrderByDescending(m => m.EntryDate)
                    .ThenByDescending(m => m.Id)
                    .Select(m => (short?)m.Status)
                    .FirstOrDefault();

                if (verificationStatus != (short)StatusEnum.Active)
                {
                    return null;
                }

                var submittedOn = db.MemChangeSet
                    .AsNoTracking()
                    .Where(m => m.ApplicationId == application.Id
                        && m.MemStatus.StatusNavigation.EnumId == (int)MemApplicationStatusEnum.Application_Submission
                        && m.IsLatest == true)
                    .OrderByDescending(m => m.EntryDate)
                    .ThenByDescending(m => m.Id)
                    .Select(m => m.EntryDate)
                    .FirstOrDefault();

                var bankDetail = db.BankDetails
                    .AsNoTracking()
                    .Where(m => m.ApplicationId == application.Id
                        && m.Status != (short)StatusEnum.InActive)
                    .OrderByDescending(m => m.EntryDate)
                    .ThenByDescending(m => m.Id)
                    .Select(m => new
                    {
                        m.Id,
                        m.BankTypeId,
                        m.BankDetails1,
                        m.DepositDate,
                        m.DepositAmount,
                        m.TotalAmount,
                        m.TotalAmountInEnglish,
                        PaymentType = m.PaymentType.Name,
                        BankName = m.BankType.Name,
                        BankBranch = m.BankType.Branch,
                        BankAccountNumber = m.BankType.AccountNo
                    })
                    .FirstOrDefault();

                var duration = db.MemberShipDuration
                    .AsNoTracking()
                    .Where(m => m.ApplicationId == application.Id
                        && m.Status != (short)StatusEnum.InActive)
                    .OrderByDescending(m => m.EntryDate)
                    .ThenByDescending(m => m.Id)
                    .Select(m => m.IsLifetime)
                    .FirstOrDefault();
                var feeVerification = db.MemChangeSet
                    .AsNoTracking()
                    .Where(m => m.ApplicationId == application.Id
                        && m.MemStatus.StatusNavigation.EnumId == (int)MemApplicationStatusEnum.Fee_Verification
                        && m.IsLatest == true)
                    .OrderByDescending(m => m.EntryDate)
                    .ThenByDescending(m => m.Id)
                    .Select(m => new { m.Status, m.Comment })
                    .FirstOrDefault();
                var hasPaidChallan = bankDetail != null && db.BankDetailChallan
                    .AsNoTracking()
                    .Any(m => m.BankDetailId == bankDetail.Id
                        && (m.Status == null || m.Status != (short)StatusEnum.InActive));

                return new CgFeeChallanDTO
                {
                    ApplicationId = application.Id,
                    SubmittedOn = submittedOn,
                    BankDetailId = bankDetail?.Id,
                    Amount = bankDetail?.TotalAmount,
                    AmountInWords = bankDetail?.TotalAmountInEnglish,
                    BankName = bankDetail?.BankName,
                    BankBranch = bankDetail?.BankBranch,
                    BankAccountNumber = bankDetail?.BankAccountNumber,
                    PaymentType = bankDetail?.PaymentType,
                    ApplicantName = application.ApplicantName,
                    ApplicantIdentity = !string.IsNullOrWhiteSpace(application.Cnic)
                        ? application.Cnic
                        : application.PassportNumber,
                    MembershipType = application.MembershipType,
                    Duration = duration.HasValue ? (duration.Value ? "Life Time" : "1 Year") : null,
                    SelectedBankTypeId = bankDetail?.BankTypeId,
                    BankAddress = bankDetail?.BankDetails1,
                    DepositDate = bankDetail?.DepositDate,
                    DepositAmount = bankDetail?.DepositAmount,
                    CanUploadPaidChallan = bankDetail != null &&
                        (feeVerification?.Status == (short)StatusEnum.Rejected ||
                         (feeVerification?.Status == (short)StatusEnum.Pending &&
                          (!bankDetail.DepositDate.HasValue || !bankDetail.DepositAmount.HasValue)) ||
                         (feeVerification == null && !hasPaidChallan)),
                    FeeVerificationStatus = feeVerification?.Status,
                    FeeVerificationComment = feeVerification?.Status == (short)StatusEnum.Rejected
                        ? feeVerification.Comment
                        : null
                };
            }
        }

        public List<DropDownList> GetCgPaidChallanBankOptions()
        {
            using var db = new CPRS_DatabaseContext();
            return db.BankType
                .AsNoTracking()
                .Where(bank => bank.IsUsed == true)
                .OrderBy(bank => bank.Name)
                .Select(bank => new DropDownList { Id = bank.Id, Name = bank.Name })
                .ToList();
        }

        public JsonReturnDTO SubmitCgPaidChallan(string userId, int bankTypeId, DateTime? depositDate, int? depositAmount, byte[] paidChallan, string contentType, string? bankAddress)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                return new JsonReturnDTO { icon = JsonIconEnum.error.ToString(), title = "Unable to submit fee details.", message = "Sign in before submitting fee details." };
            }
            if (!IsValidPaidChallanImage(paidChallan, contentType))
            {
                return new JsonReturnDTO { icon = JsonIconEnum.error.ToString(), title = "Unable to submit fee details.", message = "Upload a JPG or PNG image that is 500 KB or smaller." };
            }
            if (bankTypeId <= 0 || !depositDate.HasValue || depositAmount is null or <= 0)
            {
                return new JsonReturnDTO { icon = JsonIconEnum.error.ToString(), title = "Unable to submit fee details.", message = "Select a bank, enter the deposit date, and enter an amount greater than zero." };
            }

            using var db = new CPRS_DatabaseContext();
            using var transaction = db.Database.BeginTransaction(IsolationLevel.Serializable);

            var application = db.MembershipApplication
                .Where(m => m.Person.LoginId == userId
                    && m.MembershipCatId == (short)MembershipCategoryEnum.Computing_Graduate)
                .OrderByDescending(m => m.CreatedDate)
                .ThenByDescending(m => m.Id)
                .FirstOrDefault();
            if (application == null ||
                (application.Status != (short)MemApplicationStatusEnum.Application_Verification &&
                 application.Status != (short)MemApplicationStatusEnum.FeeChallan_Submission))
            {
                return new JsonReturnDTO { icon = JsonIconEnum.error.ToString(), title = "Unable to submit fee details.", message = "Only an accepted Computing Graduate application can receive fee details." };
            }

            var applicationVerification = db.MemChangeSet
                .Where(m => m.ApplicationId == application.Id
                    && m.MemStatus.StatusNavigation.EnumId == (int)MemApplicationStatusEnum.Application_Verification
                    && m.IsLatest == true)
                .OrderByDescending(m => m.EntryDate)
                .ThenByDescending(m => m.Id)
                .Select(m => (short?)m.Status)
                .FirstOrDefault();
            if (applicationVerification != (short)StatusEnum.Active)
            {
                return new JsonReturnDTO { icon = JsonIconEnum.error.ToString(), title = "Unable to submit fee details.", message = "Only an accepted Computing Graduate application can receive fee details." };
            }

            var bankDetail = db.BankDetails
                .Where(m => m.ApplicationId == application.Id
                    && m.Status != (short)StatusEnum.InActive)
                .OrderByDescending(m => m.EntryDate)
                .ThenByDescending(m => m.Id)
                .FirstOrDefault();
            if (bankDetail == null)
            {
                return new JsonReturnDTO { icon = JsonIconEnum.error.ToString(), title = "Unable to submit fee details.", message = "The accepted application does not have an active fee challan." };
            }

            var feeVerificationRows = db.MemChangeSet
                .Where(m => m.ApplicationId == application.Id
                    && m.MemStatus.StatusNavigation.EnumId == (int)MemApplicationStatusEnum.Fee_Verification
                    && m.IsLatest == true)
                .OrderByDescending(m => m.EntryDate)
                .ThenByDescending(m => m.Id)
                .ToList();
            var feeVerification = feeVerificationRows.FirstOrDefault();
            foreach (var duplicate in feeVerificationRows.Skip(1))
            {
                duplicate.IsLatest = false;
            }
            var isRejectedResubmission = feeVerification?.Status == (short)StatusEnum.Rejected;
            var isIncompletePendingResubmission = feeVerification?.Status == (short)StatusEnum.Pending &&
                (!bankDetail.DepositDate.HasValue || !bankDetail.DepositAmount.HasValue);
            var hasPaidChallan = db.BankDetailChallan.Any(m => m.BankDetailId == bankDetail.Id
                && (m.Status == null || m.Status != (short)StatusEnum.InActive));
            var isFirstSubmission = feeVerification == null && !hasPaidChallan;
            if (!isRejectedResubmission && !isIncompletePendingResubmission && !isFirstSubmission)
            {
                return new JsonReturnDTO { icon = JsonIconEnum.error.ToString(), title = "Unable to submit fee details.", message = "Fee details have already been submitted or are being verified." };
            }

            var selectedBank = db.BankType.FirstOrDefault(bank => bank.Id == bankTypeId && bank.IsUsed == true);
            if (selectedBank == null)
            {
                return new JsonReturnDTO { icon = JsonIconEnum.error.ToString(), title = "Unable to submit fee details.", message = "Choose an available bank." };
            }

            var feeSubmissionStatusId = db.MembershipStatusLevel
                .Where(m => m.MembershipCatId == application.MembershipCatId
                    && m.StatusNavigation.EnumId == (int)MemApplicationStatusEnum.FeeChallan_Submission)
                .OrderBy(m => m.Id)
                .Select(m => m.Id)
                .FirstOrDefault();
            var feeVerificationStatusId = db.MembershipStatusLevel
                .Where(m => m.MembershipCatId == application.MembershipCatId
                    && m.StatusNavigation.EnumId == (int)MemApplicationStatusEnum.Fee_Verification)
                .OrderBy(m => m.Id)
                .Select(m => m.Id)
                .FirstOrDefault();
            if (feeSubmissionStatusId == 0 || feeVerificationStatusId == 0)
            {
                throw new InvalidOperationException("The fee-submission or fee-verification status is not configured.");
            }

            var now = DateTime.Now;
            bankDetail.BankTypeId = selectedBank.Id;
            bankDetail.BankDetails1 = string.IsNullOrWhiteSpace(bankAddress) ? null : bankAddress.Trim();
            bankDetail.DepositDate = depositDate.Value;
            bankDetail.DepositAmount = depositAmount.Value;
            bankDetail.EntryDate = now;

            var paidChallanRow = db.BankDetailChallan
                .Where(m => m.BankDetailId == bankDetail.Id)
                .OrderByDescending(m => m.EntryDate)
                .ThenByDescending(m => m.Id)
                .FirstOrDefault();
            if (paidChallanRow == null)
            {
                db.BankDetailChallan.Add(new BankDetailChallan
                {
                    PaidChallan = paidChallan,
                    EntryDate = now,
                    Status = (short)StatusEnum.Active,
                    BankDetailId = bankDetail.Id
                });
            }
            else
            {
                paidChallanRow.PaidChallan = paidChallan;
                paidChallanRow.EntryDate = now;
                paidChallanRow.Status = (short)StatusEnum.Active;
            }

            var feeSubmissionRows = db.MemChangeSet
                .Where(m => m.ApplicationId == application.Id
                    && m.MemStatus.StatusNavigation.EnumId == (int)MemApplicationStatusEnum.FeeChallan_Submission)
                .OrderByDescending(m => m.IsLatest)
                .ThenByDescending(m => m.EntryDate)
                .ThenByDescending(m => m.Id)
                .ToList();
            var feeSubmission = feeSubmissionRows.FirstOrDefault();
            foreach (var duplicate in feeSubmissionRows.Skip(1))
            {
                duplicate.IsLatest = false;
            }
            if (feeSubmission == null)
            {
                feeSubmission = new MemChangeSet
                {
                    ApplicationId = application.Id,
                    MemStatusId = feeSubmissionStatusId
                };
                db.MemChangeSet.Add(feeSubmission);
            }
            feeSubmission.MemStatusId = feeSubmissionStatusId;
            feeSubmission.Status = (short)StatusEnum.Active;
            feeSubmission.EntryDate = now;
            feeSubmission.IsLatest = true;

            if (feeVerification == null)
            {
                feeVerification = new MemChangeSet
                {
                    ApplicationId = application.Id,
                    MemStatusId = feeVerificationStatusId
                };
                db.MemChangeSet.Add(feeVerification);
            }
            feeVerification.MemStatusId = feeVerificationStatusId;
            feeVerification.Status = (short)StatusEnum.Pending;
            feeVerification.Comment = null;
            feeVerification.EntryDate = now;
            feeVerification.IsLatest = true;

            application.Status = (short)MemApplicationStatusEnum.FeeChallan_Submission;
            db.SaveChanges();
            transaction.Commit();
            return new JsonReturnDTO
            {
                icon = JsonIconEnum.success.ToString(),
                title = "Fee details submitted",
                message = "Your paid challan has been submitted for verification."
            };
        }

        private static bool IsValidPaidChallanImage(byte[]? file, string? contentType)
        {
            if (file is null || file.Length == 0 || file.Length > 500 * 1024)
                return false;

            var isJpeg = file.Length >= 3 && file[0] == 0xFF && file[1] == 0xD8 && file[2] == 0xFF;
            var isPng = file.Length >= 8 && file.Take(8).SequenceEqual(
                new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A });
            return (isJpeg && string.Equals(contentType, "image/jpeg", StringComparison.OrdinalIgnoreCase)) ||
                (isPng && string.Equals(contentType, "image/png", StringComparison.OrdinalIgnoreCase));
        }

        // for renewal
        public ApplicationStatusDTO GetApplicationStatusForRenewalCG(string userId)
        {
            using (CPRS_DatabaseContext db = new CPRS_DatabaseContext())
            {
                var applicationId = db.MembershipApplication
                    .AsNoTracking()
                    .Where(m => m.Person.LoginId == userId)
                    .OrderByDescending(m => m.CreatedDate)
                    .ThenByDescending(m => m.Id)
                    .Select(m => (int?)m.Id)
                    .FirstOrDefault();
                if (!applicationId.HasValue)
                {
                    return null;
                }

                var applicationStatus = new ApplicationStatusDTO
                {
                    BankDetailId = db.BankDetails
                        .AsNoTracking()
                        .Where(m => m.ApplicationId == applicationId.Value
                            && m.Status != (short)StatusEnum.InActive)
                        .OrderByDescending(m => m.EntryDate)
                        .ThenByDescending(m => m.Id)
                        .Select(m => (int?)m.Id)
                        .FirstOrDefault()
                        .GetValueOrDefault()
                };
                var latestStatuses = db.MemChangeSet
                    .AsNoTracking()
                    .Where(m => m.ApplicationId == applicationId.Value && m.IsLatest == true)
                    .Select(m => new
                    {
                        EnumId = m.MemStatus.StatusNavigation.EnumId,
                        m.Status,
                        m.Comment,
                        m.EntryDate,
                        m.Id
                    })
                    .ToList()
                    .GroupBy(m => m.EnumId)
                    .Select(group => group
                        .OrderByDescending(m => m.EntryDate)
                        .ThenByDescending(m => m.Id)
                        .First());

                foreach (var status in latestStatuses)
                {
                    switch ((MemApplicationStatusEnum)status.EnumId)
                    {
                        case MemApplicationStatusEnum.Account_Activation:
                            applicationStatus.AccountActivation = status.Status;
                            break;
                        case MemApplicationStatusEnum.Email_Verification:
                            applicationStatus.EmailVerification = status.Status;
                            break;
                        case MemApplicationStatusEnum.Application_Submission:
                            applicationStatus.ApplicationSubmission = status.Status;
                            break;
                        case MemApplicationStatusEnum.Application_Verification:
                            applicationStatus.ApplicationVerification = status.Status;
                            applicationStatus.ApplicationVerificationMessage = status.Comment ?? string.Empty;
                            break;
                        case MemApplicationStatusEnum.FeeChallan_Submission:
                            applicationStatus.FeeSubmission = status.Status;
                            break;
                        case MemApplicationStatusEnum.Fee_Verification:
                            applicationStatus.FeeVerification = status.Status;
                            applicationStatus.FeeVerficationMessage = status.Comment ?? string.Empty;
                            break;
                        case MemApplicationStatusEnum.NCEAC_No_Allotment:
                            applicationStatus.NoAllotment = status.Status;
                            applicationStatus.NoAllotmentMessage = status.Comment ?? string.Empty;
                            break;
                        case MemApplicationStatusEnum.Renewal_Fee_Challan_Submission:
                            applicationStatus.RenewalFeeChallanSubmission = status.Status;
                            applicationStatus.RenewalFeeChallanSubmissionMessage = status.Comment ?? string.Empty;
                            break;
                        case MemApplicationStatusEnum.Renewal_Fee_Verification:
                            applicationStatus.RenewalFeeVerification = status.Status;
                            applicationStatus.RenewalFeeVerificationMessage = status.Comment ?? string.Empty;
                            break;
                        case MemApplicationStatusEnum.Renewed:
                            applicationStatus.Renewed = status.Status;
                            applicationStatus.RenewedMessage = status.Comment ?? string.Empty;
                            break;
                    }
                }

                return applicationStatus;
            }
        }

        public JsonReturnDTO ApplyForRenewal(string userId, int memTypeId)
        {

            try
            {
                using (CPRS_DatabaseContext db = new CPRS_DatabaseContext())
                {
                    using (var trans = db.Database.BeginTransaction())
                    {
                        // Check appling user has already registered and it has in numberallotment status
                        var membership = db.MembershipApplication
                            .Include(m => m.MembershipCat)
                                .ThenInclude(m => m.MembershipFee)
                                    .ThenInclude(m => m.FeeCategory)
                            .Where(m => m.Person.LoginId == userId)
                            .OrderByDescending(m => m.CreatedDate)
                            .ThenByDescending(m => m.Id)
                            .FirstOrDefault();
                        if (membership != null
                            && membership.Status == (short)MemApplicationStatusEnum.NCEAC_No_Allotment)
                        {
                            // Check its memberhip is non-life time and expired 
                            var RegMemDuration = db.RegMembershipDuration
                                .Where(m => m.RegMembership.Application.Id == membership.Id
                                    && m.Status == (short)StatusEnum.Active)
                                .OrderByDescending(m => m.Id)
                                .FirstOrDefault();
                            if(RegMemDuration != null)
                            {
                                if(RegMemDuration.IsLifeTime != true && RegMemDuration.ExpiryDate != null )
                                {
                                    DateTime ExpiryDate = DateTime.Parse(RegMemDuration.ExpiryDate.Value.ToString("dd-MMM-yyyy"));
                                    DateTime CurrentDate = DateTime.Now;

                                    if (CurrentDate.Date > ExpiryDate.Date)
                                    {
                                        // get exisiting change set
                                        //var changeset = RegMemDuration.RegMembership.Application.MemChangeSet
                                        //    .Where(m => m.ApplicationId == membership.Id && m.Status == (short)StatusEnum.Active && m.IsLatest == true).ToList();
                                        var changeset = db.MemChangeSet
                                            .Include(m => m.MemStatus)
                                                .ThenInclude(m => m.StatusNavigation)
                                            .Where(m => m.ApplicationId == membership.Id && m.IsLatest == true)
                                            .ToList();

                                        if (changeset.Count != 0)
                                        {
                                            // Inactive If exisiting statuses are present in changeset.
                                            foreach (var status in changeset)
                                            {
                                                if (status.MemStatus.StatusNavigation.EnumId == (short)MemApplicationStatusEnum.Renewal_Fee_Challan_Submission)
                                                {
                                                    status.Status = (short)StatusEnum.InActive;
                                                    status.IsLatest = false;
                                                    db.Entry(status).State = EntityState.Modified;
                                                }
                                                if (status.MemStatus.StatusNavigation.EnumId == (short)MemApplicationStatusEnum.Renewal_Fee_Verification)
                                                {
                                                    status.Status = (short)StatusEnum.InActive;
                                                    status.IsLatest = false;
                                                    db.Entry(status).State = EntityState.Modified;
                                                }
                                                if (status.MemStatus.StatusNavigation.EnumId == (short)MemApplicationStatusEnum.Renewed)
                                                {
                                                    status.Status = (short)StatusEnum.InActive;
                                                    status.IsLatest = false;
                                                    db.Entry(status).State = EntityState.Modified;
                                                }
                                            }

                                            //Add Renewal Statuses in membership changeset
                                            var memStatusLevel = db.MembershipStatusLevel
                                                .Where(m => m.MembershipCatId == membership.MembershipCatId
                                                    && m.StatusNavigation.EnumId == (short)MemApplicationStatusEnum.Renewal_Fee_Challan_Submission)
                                                .OrderBy(m => m.Id)
                                                .FirstOrDefault();
                                            if(memStatusLevel != null)
                                            {
                                                db.MemChangeSet.Add(new MemChangeSet
                                                {
                                                    ApplicationId = membership.Id,
                                                    MemStatusId = memStatusLevel.Id,
                                                    EntryDate = DateTime.Now,
                                                    Status = (short)StatusEnum.Pending,
                                                    IsLatest = true
                                                });
                                            }
                                            else
                                            {
                                                trans.Rollback();
                                                return new JsonReturnDTO { icon = JsonIconEnum.error.ToString(), message = "Unable to renew.", title = JsonIconEnum.error.ToString() };
                                            }
                                            //inactive exisiting MemDuration
                                            //var membershipDuration = db.MemberShipDuration.SingleOrDefault(z => z.ApplicationId == membership.Id);// old query
                                            var membershipDuration = db.MemberShipDuration
                                                .Where(z => z.ApplicationId == membership.Id
                                                    && z.Status == (short)StatusEnum.Active)
                                                .OrderByDescending(z => z.Id)
                                                .FirstOrDefault();
                                            if (membershipDuration == null)
                                            {
                                                trans.Rollback();
                                                return new JsonReturnDTO { icon = JsonIconEnum.error.ToString(), message = "Unable to renew.", title = JsonIconEnum.error.ToString() };
                                            }
                                            membershipDuration.Status = (short)StatusEnum.InActive;

                                            //Add new   MemDuration for Renewal
                                            var RenewMemDuration = new MemberShipDuration
                                            {
                                                ApplicationId = membership.Id,
                                                StartDate = null,
                                                EntryDate = DateTime.Now,
                                                Status = (short)StatusEnum.Pending,
                                            };
                                            if (memTypeId == (int)MembershipTypeEnum.Life_Time)
                                            {
                                                RenewMemDuration.ExpiryDate = null;
                                                RenewMemDuration.IsLifetime = true;
                                            }
                                            else
                                            {
                                                RenewMemDuration.ExpiryDate = null;
                                                RenewMemDuration.IsLifetime = false;
                                            }
                                            db.MemberShipDuration.Add(RenewMemDuration);
                                            // Bank fee detail
                                            var bankfee = db.BankDetails
                                                .Where(m => m.ApplicationId == membership.Id
                                                    && m.Status == (short)StatusEnum.Active)
                                                .OrderByDescending(m => m.EntryDate)
                                                .ThenByDescending(m => m.Id)
                                                .FirstOrDefault();
                                            if (bankfee == null)
                                            {
                                                trans.Rollback();
                                                return new JsonReturnDTO { icon = JsonIconEnum.error.ToString(), message = "Unable to renew.", title = JsonIconEnum.error.ToString() };
                                            }
                                            if (bankfee != null)
                                            {
                                                // inactive (status:4) to exisiting bank detail
                                                bankfee.Status = (short)StatusEnum.InActive;
                                                db.Entry(bankfee).State = EntityState.Modified;
                                                // inactive existing bank challan detail
                                                var bankfeechallan = db.BankDetailChallan
                                                    .Where(m => m.BankDetailId == bankfee.Id
                                                        && m.Status == (short)StatusEnum.Active)
                                                    .OrderByDescending(m => m.EntryDate)
                                                    .ThenByDescending(m => m.Id)
                                                    .FirstOrDefault();
                                                if(bankfeechallan != null)
                                                {
                                                    bankfeechallan.Status = (short)StatusEnum.InActive;
                                                    db.Entry(bankfeechallan).State = EntityState.Modified;
                                                }
                                                // Add new bank detail
                                                var bankDetail = new BankDetails
                                                {
                                                    ApplicationId = bankfee.ApplicationId,
                                                    Status = (short)StatusEnum.Pending,
                                                    EntryDate = DateTime.Now
                                                };
                                                var bankType = db.BankType
                                                    .Where(m => m.IsUsed == true && m.Status == (short)StatusEnum.Active)
                                                    .OrderBy(m => m.Id)
                                                    .FirstOrDefault();
                                                if (bankType == null)
                                                {
                                                    trans.Rollback();
                                                    return new JsonReturnDTO { icon = JsonIconEnum.error.ToString(), message = "Unable to renew.", title = JsonIconEnum.error.ToString() };
                                                }
                                                bankDetail.BankTypeId = bankType.Id;
                                                
                                                if (RenewMemDuration != null)
                                                {
                                                    if (RenewMemDuration.IsLifetime == false)
                                                    {
                                                        // for 1 year
                                                        var fee = membership.MembershipCat.MembershipFee
                                                            .Where(m => m.FeeCategory.EnumId == (int)FeeCategoryEnum.OneYear)
                                                            .OrderBy(m => m.Id)
                                                            .FirstOrDefault();
                                                        if (fee == null)
                                                        {
                                                            trans.Rollback();
                                                            return new JsonReturnDTO { icon = JsonIconEnum.error.ToString(), message = "Unable to renew.", title = JsonIconEnum.error.ToString() };
                                                        }
                                                        bankDetail.TotalAmount = fee.Fee;
                                                        bankDetail.TotalAmountInEnglish = fee.FeeInEnglish;
                                                    }
                                                    else
                                                    {
                                                        // for life time
                                                        var fee = membership.MembershipCat.MembershipFee
                                                            .Where(m => m.FeeCategory.EnumId == (int)FeeCategoryEnum.LifeTime)
                                                            .OrderBy(m => m.Id)
                                                            .FirstOrDefault();
                                                        if (fee == null)
                                                        {
                                                            trans.Rollback();
                                                            return new JsonReturnDTO { icon = JsonIconEnum.error.ToString(), message = "Unable to renew.", title = JsonIconEnum.error.ToString() };
                                                        }
                                                        bankDetail.TotalAmount = fee.Fee;
                                                        bankDetail.TotalAmountInEnglish = fee.FeeInEnglish;
                                                    }
                                                }
                                                db.BankDetails.Add(bankDetail);
                                            }
                                            //else
                                            //{
                                            //    var membershipDuration = applicantEntities.MemberShipDurations.SingleOrDefault(z => z.ApplicationId == ApplicationId);
                                            //    if (membershipDuration != null)
                                            //    {
                                            //        if (membershipDuration.IsLifetime == false)
                                            //        {
                                            //            var fee = appChangeSet.MembershipApplication.MembershipCategory.MembershipFees.SingleOrDefault(m => m.FeeCategory.EnumId == (int)FeeCategoryEnum.OneYear);
                                            //            bankfee.TotalAmount = fee.Fee;
                                            //            bankfee.TotalAmountInEnglish = fee.FeeInEnglish;
                                            //        }
                                            //        else
                                            //        {
                                            //            var fee = appChangeSet.MembershipApplication.MembershipCategory.MembershipFees.SingleOrDefault(m => m.FeeCategory.EnumId == (int)FeeCategoryEnum.LifeTime);
                                            //            bankfee.TotalAmount = fee.Fee;
                                            //            bankfee.TotalAmountInEnglish = fee.FeeInEnglish;
                                            //        }
                                            //    }
                                            //    applicantEntities.SaveChanges();
                                            //}



                                            // Add Card entry

                                            //Add new record in renew
                                            //var renewalRow = new Renewal
                                            //{
                                            //    RegMemId = RegMemDuration.RegMembership.Id,
                                            //    //MemFeeId = Membershipfee ID,
                                            //    EntryDate = DateTime.Now,
                                            //    Status = (short)StatusEnum.Active
                                            //};
                                            //db.Renewal.Add(renewalRow);
                                            //db.SaveChanges();


                                            // Change application status to Fee submission pending
                                            //var statusId = db.MembershipStatusLevel.Where(m => m.StatusNavigation.EnumId == (short)MemApplicationStatusEnum.Renewal_Fee_Challan_Submission).FirstOrDefault().Id;
                                            membership.Status = (short)MemApplicationStatusEnum.Renewal_Fee_Challan_Submission;
                                            db.SaveChanges();

                                            // transction save
                                            trans.Commit();

                                            return new JsonReturnDTO { icon = JsonIconEnum.success.ToString(), message = "Challan Generated successfully.", title = JsonIconEnum.success.ToString() };
                                            
                                        }
                                        
                                    }
                                    else
                                    {
                                        trans.Rollback();
                                        return new JsonReturnDTO { icon = JsonIconEnum.error.ToString(), message = "Your Membership is not expired yet.", title = JsonIconEnum.error.ToString() };
                                    }

                                }
                            }
                            

                            // For else id reg mem duration not present
                            trans.Rollback();
                            return new JsonReturnDTO { icon = JsonIconEnum.error.ToString(), message = "Unable to renew.", title = JsonIconEnum.error.ToString() };
                        }
                        else
                        {
                            trans.Rollback();
                            return new JsonReturnDTO { icon = JsonIconEnum.error.ToString(), message = "You are unauthorized to avail the option.", title = JsonIconEnum.error.ToString() };
                        }
                    }
                }
            }
            catch (Exception e)
            {
                Trace.TraceError("Unable to apply for renewal: {0}", e);
                return new JsonReturnDTO { icon = JsonIconEnum.error.ToString(), message = "You are unauthorized to avail the option.", title = JsonIconEnum.error.ToString() };
            }
        }


        public bool ApplicationIsSubmitted(string userId)
        {
            using (CPRS_DatabaseContext db = new CPRS_DatabaseContext())
            {
                var membership = db.MembershipApplication.FirstOrDefault(m => m.Person.LoginId == userId);
                if (membership != null)
                {
                    if (membership.Status == (short)MemApplicationStatusEnum.Account_Activation)
                    {
                        return false;
                    }
                    else if (membership.Status == (short)MemApplicationStatusEnum.Email_Verification)
                    {
                        return false;
                    }
                    else
                    {
                        return true;
                    }
                }
                else
                {
                    return false;
                }
            }
        }

        //public bool ApplicationIsSubmitted(string userId)
        //{

        //        using (CPRS_DatabaseContext db = new CPRS_DatabaseContext())
        //        {
        //            var membership = db.MembershipApplication.FirstOrDefault(m => m.Person.LoginId == userId);
        //            if (membership.Status==(short)MemApplicationStatusEnum.Account_Activation)
        //            {
        //                return false;
        //            }
        //            else if (membership.Status == (short)MemApplicationStatusEnum.Email_Verification)
        //            {
        //                return false;

        //            }
        //            else
        //            {
        //                return true;
        //            }
        //        }


        //}


    }
}
