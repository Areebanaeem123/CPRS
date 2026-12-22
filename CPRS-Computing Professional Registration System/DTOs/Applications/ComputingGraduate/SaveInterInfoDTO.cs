using System;
using System.Collections.Generic;
using System.Text;

namespace DTO.Qualification
{
    public class SaveInterInfoDTO
    {
        public int BoardNameID { get; set; }
        public int CertificateID { get; set; }
        public int BatchYearID { get; set; }
        public int PassingYearID { get; set; }
        public float Percentage { get; set; }
        public int Totalmarks { get; set; }
        public int ObtainedMarks { get; set; }
        public byte[] Marksheetfile { set; get; }
        public byte[] CertificateFile { set; get; }

    }
}
