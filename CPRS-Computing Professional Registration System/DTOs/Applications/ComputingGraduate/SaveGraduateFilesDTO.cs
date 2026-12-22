using System;
using System.Collections.Generic;
using System.Text;

namespace DTO.Qualification
{
    public class SaveGraduateFilesDTO
    {
        public byte[] Transcript1 { set; get; }
        public byte[] Transcript2 { set; get; }
        public byte[] Degree { set; get; }
    }
}
