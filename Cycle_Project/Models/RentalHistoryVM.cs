using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace Cycle_Project.Models
{
    public class RentalHistoryVM
    {
        public int RentalId { get; set; }
        public string CycleName { get; set; }
        public DateTime? StartTime { get; set; }
        public DateTime? EndTime { get; set; }
        public decimal TotalAmount { get; set; }
        public string Status { get; set; } // Completed, Cancelled, Rejected, Ongoing
    }
}