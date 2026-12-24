using System;
using System.Collections.Generic;
using System.Text;

namespace DTO.DocumentUpload
{
    public class DocumentUploadDTO
    {
        public byte[]? ApplicantPhoto { get; set; }
        public string? ApplicantPhotoContentType { get; set; }
        public byte[]? CnicFront { get; set; }
        public string? CnicFrontContentType { get; set; }
        public byte[]? CnicBack { get; set; }
        public string? CnicBackContentType { get; set; }
    }
}
