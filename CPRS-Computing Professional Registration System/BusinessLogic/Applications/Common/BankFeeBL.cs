using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using CPRS_Data_Access_Layer.Models;
using DTO.DropDown;
using DTO.JsonModel;
using DTO.Membership;
using Interfaces.Applications.Common;
using Microsoft.EntityFrameworkCore;
using ReturnCodes;

namespace CPRS_Business_Logic.Applications.Common
{
    public class BankFeeBL : IBankFeeBL
    {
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
    }
}
