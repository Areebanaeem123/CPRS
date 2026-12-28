using System;
using System.Collections.Generic;

namespace CPRS_Data_Access_Layer.Models
{
    public partial class GraduateQualification
    {
        public GraduateQualification()
        {
            GraduateDocument = new HashSet<GraduateDocument>();
            MembershipGraduateQualification = new HashSet<MembershipGraduateQualification>();
        }

        public int Id { get; set; }
        public int QualificationId { get; set; }
        public int InstituteId { get; set; }
        public int ProgramCatId { get; set; }
        public string? ProgramName { get; set; }
        public int IntakeBatchYear { get; set; }
        public short IntakeBatchSession { get; set; }
        public int CompletionYear { get; set; }
        public double? ObtainedCgpa { get; set; }
        public double? TotalCgpa { get; set; }
        public double? Percentage { get; set; }
        public bool IsAccreditated { get; set; }
        public bool HecAttestedDegree { get; set; }
        public bool IsLocked { get; set; }
        public string? HecticketNumber { get; set; }
        public short? Status { get; set; }
        public bool? IsDone { get; set; }
        public bool? IsAffiliated { get; set; }
        public int? DegreeAwardingId { get; set; }

        public virtual DegreeAwardingInstitute DegreeAwarding { get; set; }
        public virtual Institute Institute { get; set; }
        public virtual ProgramCategory ProgramCat { get; set; }
        public virtual Qualification Qualification { get; set; }
        public virtual ICollection<GraduateDocument> GraduateDocument { get; set; }
        public virtual ICollection<MembershipGraduateQualification> MembershipGraduateQualification { get; set; }
    }
}
