using System;
using System.Collections.Generic;
using System.Text;

namespace DTO.DocumentUpload
{
    public class DocumentUploadDTO
    {
        public byte[] ApplicantPhoto { set; get; }
        public byte[] CnicFront { set; get; }
        public byte[] CnicBack { set; get; }
    }
}
