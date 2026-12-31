using System;
using System.Collections.Generic;
using System.Text;

namespace DTO.Qualification
{
    public class SaveMatricInfoDTO
    {
        public int BoardNameID { get; set; }
        public int CertificateID { get; set; }
        public int BatchYearID { get; set; }
        public int PassingYearID { get; set; }
        public float Percentage { get; set; }
        public int Totalmarks { get; set; }
        public int ObtainedMarks { get; set; }
        public byte[]? MarksheetFile { get; set; }
        public string? MarksheetContentType { get; set; }
        public byte[]? CertificateFile { get; set; }
        public string? CertificateContentType { get; set; }
    }
}
