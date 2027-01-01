using DTO.Basic_Information;
using DTO.DocumentUpload;
using DTO.Qualification;
using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.Text;

namespace DTO.Membership
{
    public class GetCompGradInfoDTO
    {
        public BasicInformationDTO basicinfo = new BasicInformationDTO();
        public MailingInformationDTO mailinginfo = new MailingInformationDTO();
        public DomicileInformationDTO domicileinfo = new DomicileInformationDTO();
        public DocUploadDTO documentinfo = new DocUploadDTO();
        public MatricInformationDTO matricinfo = new MatricInformationDTO();
        public InterInformationDTO intermitiateinfo = new InterInformationDTO();
        public GraduationInformationDTO graduationinfo = new GraduationInformationDTO();
        public ReviewApplicationDTO reviewapplication = new ReviewApplicationDTO();
        public ApplicationStatusDTO applicationStatus = new ApplicationStatusDTO();
        public EmploymentDTO employmentInfo = new EmploymentDTO();

    }

    public class CgApplicationProgressDTO
    {
        public Dictionary<string, bool> Steps { get; set; } = new();
        public List<string> MissingSteps { get; set; } = new();
        public bool? IsAccredited { get; set; }
        public bool IsSubmitted { get; set; }
    }

    public class BasicInformationDTO
    {
        public string ApplicantName { get; set; }
        public string FatherName { get; set; }
        public string MotherName { get; set; }
        public string CNIC { get; set; }
        public DateTime DOB { get; set; }
        public string Email { get; set; }
        public string NationalityID { get; set; }
        public string PhoneNumber { get; set; }
        public int ReligionID { get; set; }
        public int GenderID { get; set; }
        public bool IsPakistani { get; set; }
        public bool IsDone { get; set; }
    }

    public class MailingInformationDTO
    {
        public string Address { get; set; }
        public int CityID { get; set; }
        public int DistrictID { get; set; }
        public int ProvinceID { get; set; }
        public int CountryID { get; set; }
        public bool IsPakistani { get; set; }
        public bool IsDone { get; set; }
    }

    public class DomicileInformationDTO
    {
        public string PermanentAddress { get; set; }
        public int CityID { get; set; }
        public int DistrictID { get; set; }
        public int DomicileProvinceID { get; set; }
        public int CountryID { get; set; }
        public bool IsPakistani { get; set; }
        public bool IsDone { get; set; }
    }


    public class DocUploadDTO
    {
        public string ProfilePhoto { get; set; }
        public string CNICFrontSide { get; set; }
        public string CNICBackSide { get; set; }
        public bool IsDone { get; set; }
    }

    public class MatricInformationDTO
    {
        public int BoardNameID { get; set; }
        public int CertificateID { get; set; }
        public int BatchYearID { get; set; }
        public int PassingYearID { get; set; }
        public float Percentage { get; set; }
        public int Totalmarks { get; set; }
        public int ObtainedMarks { get; set; }
        public string? MarksheetFile { get; set; }
        public string? CertificateFile { get; set; }
        public bool IsDone { get; set; }

    }

    public class InterInformationDTO
    {
        public int BoardNameID { get; set; }
        public int CertificateID { get; set; }
        public int BatchYearID { get; set; }
        public int PassingYearID { get; set; }
        public float Percentage { get; set; }
        public int Totalmarks { get; set; }
        public int ObtainedMarks { get; set; }
        public string? MarksheetFile { set; get; }
        public string? CertificateFile { set; get; }
        public bool IsDone { get; set; }

    }

    public class GraduationInformationDTO
    {
        public int InstituteID { get; set; }
        public int ProgramCategoryID { get; set; }
        public int IntakeBatchYearID { get; set; }
        public int IntakeBatchSessionID { get; set; }
        public int CompletionYear { get; set; }
        public int? DegreeAwardingInstituteID { get; set; }
        public bool IsAffiliated { get; set; }
        public bool IsLocked { get; set; }
        public bool IsAccredited { get; set; }
        public string? Institute { get; set; }
        public string? ProgramCat { get; set; }
        public string? InstituteType { get; set; }
        public string? DegreeAwardingInstituteName { get; set; }
        public string? IntakeBatchYear { get; set; }
        public string? IntakeBatchSession { get; set; }
        public string? PassingYear { get; set; }
        public float ObtainedCGPA { get; set; }
        public float TotalCGPA { get; set; }
        public bool IsAttested { get; set; }
        public bool IsTicketNumberRequired { get; set; }
        public string? TicketNumber { get; set; }
        public string? Transcript1 { get; set; }
        public string? Transcript2 { get; set; }
        public string? Degree { get; set; }
        public bool IsDone { get; set; }
    }

    public class EmploymentDTO
    {
        public int CompanyId { get; set; }
        public string? CompanyName { get; set; }

        public string? FYPProjectName { get; set; }
        public string? OtherCompanyName { get; set; }

        public int EmploymentTypeId { get; set; }

        public string? Designation { get; set; }
        public string? ContactNo { get; set; }
        public int MaxSalary { get; set; }
        public int MinSalary { get; set; }


        //public DateTime joiningDate { get; set; }
        //public DateTime leavingDate { get; set; }
        
        public DateTime? joiningDate { get; set; }
        public DateTime? leavingDate { get; set; }




        public double Experience { get; set; }

        public bool? IsEmployed { get; set; }

        public bool IsDone { get; set; }

    }
    public class AddNewEmpDTO
    {
        public int EmpCompanyId { get; set; }
        public string EmpCompanyName { get; set; }

        public string EmpFYPName { get; set; }
        public string EmpOtherCompanyName { get; set; }

        public int EmpEmploymentTypeId { get; set; }

        public string EmpDesignation { get; set; }
        public string EmpContactNo { get; set; }
        public int EmpMaxSalary { get; set; }
        public int EmpMinSalary { get; set; }

        public DateTime EmpjoiningDate { get; set; }
        public DateTime EmpleavingDate { get; set; }

        public int EmpExperience { get; set; }

        public bool EmpIsEmployed { get; set; }
        public bool EmpIsDone { get; set; }

    }

    public class ReviewApplicationDTO
    {
        // Basic Information
        public string ApplicantName { get; set; }
        public string FatherName { get; set; }
        public string MotherName { get; set; }
        public string CNIC { get; set; }
        public string DOB { get; set; }
        public string Email { get; set; }
        //public string NationalityID { get; set; }
        public string Nationality { get; set; }
        public string PhoneNumber { get; set; }
        //public int ReligionID { get; set; }
        public string Religion { get; set; }
        //public int GenderID { get; set; }
        public string Gender { get; set; }

        // Mailing Address
        public string Address { get; set; }
        //public int CityID { get; set; }
        public string City { get; set; }
        //public int DistrictID { get; set; }
        public string District { get; set; }
        //public int ProvinceID { get; set; }
        public string Province { get; set; }
        //public int CountryID { get; set; }
        public string Country { get; set; }
        public bool IsPakistani { get; set; }

        // Domicile Information
        public string PermanentAddress { get; set; }
        //public int CityID { get; set; }
        public string DomicileCity { get; set; }
        //public int DistrictID { get; set; }
        public string DomicileDistrict { get; set; }
        //public int DomicileProvinceID { get; set; }
        public string DomicileProvince { get; set; }
        //public int CountryID { get; set; }
        public string DomicileCountry { get; set; }

        // Documents
        public string ProfilePhoto { get; set; }
        public string CNICFrontSide { get; set; }
        public string CNICBackSide { get; set; }

        // Matric Information

        //public int BoardNameID { get; set; }
        public string MatricBoardName { get; set; }
        //public int CertificateID { get; set; }
        public string MatricCertificate { get; set; }
        //public int BatchYearID { get; set; }
        public string MatricBatchYear { get; set; }
        //public int PassingYearID { get; set; }
        public string MatricPassingYear { get; set; }
        public string MatricPercentage { get; set; }
        public string MatricTotalmarks { get; set; }
        public string MatricObtainedMarks { get; set; }
        public string? MatricMarksheetDocument { get; set; }
        public string? MatricCertificateDocument { get; set; }


        // intermediate

        //public int BoardNameID { get; set; }
        public string InterBoardName { get; set; }
        //public int CertificateID { get; set; }
        public string InterCertificate { get; set; }
        //public int BatchYearID { get; set; }
        public string InterBatchYear { get; set; }
        //public int PassingYearID { get; set; }
        public string InterPassingYear { get; set; }
        public string InterPercentage { get; set; }
        public string InterMarksheet { get; set; }
        public string IntermediateCertificate { get; set; }
        public string InterTotalmarks { get; set; }
        public string InterObtainedMarks { get; set; }

        // Graduate Info
        //public int InstituteID { get; set; }
        public string Institute { get; set; }
        //public int ProgramCatID { get; set; }
        public string ProgramCat { get; set; }
        public string InstituteType { get; set; }
        public string DegreeAwardingInstituteName { get; set; }
        //public int IntakeBatchYearID { get; set; }
        public string IntakeBatchYear { get; set; }
        public string IntakeBatchSession { get; set; }
        //public int PassingYearID { get; set; }
        public string PassingYear { get; set; }
        public string CGPA { get; set; }
        public string TotalCGPA { get; set; }
        public string Transcript1 { get; set; }
        public string Transcript2Optional { get; set; }
        public string Degree { get; set; }
        public bool IsAttested { get; set; }
        public bool IsTicketNumberRequired { get; set; }
        public string TicketNumber { get; set; }
        public bool? IsAccredited { get; set; }

        // Employment Properties



        public int CompanyId { get; set; }
        public string CompanyName { get; set; }

        public string FYPProjectName { get; set; }
        public string OtherCompanyName { get; set; }

        public int EmploymentTypeId { get; set; }
        public string? EmploymentType { get; set; }

        public string Designation { get; set; }
        public string ContactNo { get; set; }
        public int MaxSalary { get; set; }
        public int MinSalary { get; set; }


        //public DateTime joiningDate { get; set; }
        //public DateTime leavingDate { get; set; }

        public string joiningDate { get; set; }
        public string leavingDate { get; set; }




        public double? Experience { get; set; }

        public bool IsEmployed { get; set; }


   //     public EmploymentDTO employeeDTO { get; set; }



    }

    public class ApplicationStatusDTO
    {
        public int AccountActivation { set; get; }
        public int EmailVerification { set; get; }
        public int ApplicationSubmission { set; get; }
        public int ApplicationVerification { set; get; }
        public string ApplicationVerificationMessage { set; get; }
        public int FeeSubmission { set; get; }
        public int FeeVerification { set; get; }
        public string FeeVerficationMessage { set; get; }
        public int NoAllotment { set; get; }
        public string NoAllotmentMessage { set; get; }
        public int RenewalFeeChallanSubmission { set; get; }
        public string RenewalFeeChallanSubmissionMessage { set; get; }
        public int RenewalFeeVerification { set; get; }
        public string RenewalFeeVerificationMessage { set; get; }
        public int Renewed { set; get; }
        public string RenewedMessage { set; get; }

        public int BankDetailId { get; set; }
    }

    public class CgOverviewTimelineDTO
    {
        public short? ApplicationStatus { get; set; }
        public short? VerificationStatus { get; set; }
        public string? VerificationComment { get; set; }
    }

    public class CgFeeChallanDTO
    {
        public int ApplicationId { get; set; }
        public DateTime? SubmittedOn { get; set; }
        public int? BankDetailId { get; set; }
        public int? Amount { get; set; }
        public string? AmountInWords { get; set; }
        public string? BankName { get; set; }
        public string? BankBranch { get; set; }
        public string? BankAccountNumber { get; set; }
        public string? PaymentType { get; set; }
        public string? ApplicantName { get; set; }
        public string? ApplicantIdentity { get; set; }
        public string? MembershipType { get; set; }
        public string? Duration { get; set; }
        public int? SelectedBankTypeId { get; set; }
        public string? BankAddress { get; set; }
        public DateTime? DepositDate { get; set; }
        public int? DepositAmount { get; set; }
        public bool CanUploadPaidChallan { get; set; }
        public short? FeeVerificationStatus { get; set; }
        public string? FeeVerificationComment { get; set; }
    }
}
