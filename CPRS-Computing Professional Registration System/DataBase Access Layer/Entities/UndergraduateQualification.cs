using System;
using System.Collections.Generic;

namespace CPRS_Data_Access_Layer.Models
{
    public partial class UndergraduateQualification
    {
        public UndergraduateQualification()
        {
            MemUnderGraduateQualification = new HashSet<MemUnderGraduateQualification>();
            UndergraduateDocument = new HashSet<UndergraduateDocument>();
        }

        public int Id { get; set; }
        public int QualificationId { get; set; }
        public int BoardId { get; set; }
        public int ProgramCatId { get; set; }
        public int? InTakeBatchYear { get; set; }
        public int? PassingYear { get; set; }
        public int? ObtainedMarks { get; set; }
        public double? Percentage { get; set; }
        public bool Islocked { get; set; }
        public short? Status { get; set; }
        public int? TotalMarks { get; set; }
        public bool? IsDone { get; set; }

        public virtual Board Board { get; set; }
        public virtual ProgramCategory ProgramCat { get; set; }
        public virtual Qualification Qualification { get; set; }
        public virtual ICollection<MemUnderGraduateQualification> MemUnderGraduateQualification { get; set; }
        public virtual ICollection<UndergraduateDocument> UndergraduateDocument { get; set; }
    }
}
