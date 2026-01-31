using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace Cycle_Project.Models
{
    public class RentalRequestVM
    {
        public int RequestId { get; set; }
        public int CycleId { get; set; }
        public int UserId { get; set; }
        public int AvailabilityId { get; set; }

        // Slot timing
        public DateTime? BookingFrom { get; set; }
        public DateTime? BookingTo { get; set; }

        // Tracking properties
        public DateTime? CreatedDate { get; set; }
        public bool? VendorApproved { get; set; }
        public bool? IsPaid { get; set; }

        // Request status
        public string RequestStatus { get; set; }

        public DateTime? RequestDate { get; set; }
    }
}