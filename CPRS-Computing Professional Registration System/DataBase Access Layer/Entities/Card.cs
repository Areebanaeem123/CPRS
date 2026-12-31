using System;
using System.Collections.Generic;

namespace CPRS_Data_Access_Layer.Models
{
    public partial class Card
    {
        public int Id { get; set; }
        public int? RegMemId { get; set; }
        public string CardNumber { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime? ExpiryDate { get; set; }
        public DateTime EntryDate { get; set; }
        public short Status { get; set; }
        public string CardType { get; set; }
        public string CardYear { get; set; }
        public string CardFullNumber { get; set; }

        public virtual RegisteredMembership RegMem { get; set; }
    }
}
