using System;
using System.Collections.Generic;
using System.Text;

namespace DTO.JsonModel
{
    public class JsonReturnDTO
    {
        public string title { set; get; }
        public string icon { set; get; }
        public string message { set; get; }
        public bool isCpEligible { get; set; } = false;
    }
}
