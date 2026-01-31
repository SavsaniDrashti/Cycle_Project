using System;
using System.Collections.Generic;
using System.Linq;

namespace Cycle_Project.Models.ViewModels
{
    public class BookingViewModel
    {
        // Cycle Info
        public int CycleId { get; set; }
        public string CycleName { get; set; }
        public decimal? PricePerHour { get; set; }
        public string Description { get; set; }

        // Rental Request Info
        public int RequestId { get; set; }
        public DateTime? RequestDate { get; set; }
        public bool? VendorApproved { get; set; }
        public bool? IsPaid { get; set; }

        // User Info
        public string UserFullName { get; set; }
        public string UserEmail { get; set; }
        public string UserPhone { get; set; }

        // Rental Info
        public DateTime? StartTime { get; set; }
        public DateTime? EndTime { get; set; }
        public int? TotalMinutes { get; set; }
        public decimal? FinalPrice { get; set; }
        public decimal? TotalAmount { get; set; }

        // Slot Info
        public DateTime AvailableFrom { get; set; }
        public DateTime AvailableTo { get; set; }

        // Payment Info
        public decimal PaidAmount { get; set; } // Sum of payments
        public List<PaymentDetail> Payments { get; set; } = new List<PaymentDetail>();

        // Computed properties
        public double HoursUsed => TotalMinutes.HasValue ? Math.Ceiling((double)TotalMinutes / 60) : 0;

        public string PaymentStatus
        {
            get
            {
                if (FinalPrice.HasValue && TotalAmount.HasValue)
                {
                    if (FinalPrice > TotalAmount) return $"Extra Payment: ₹{(FinalPrice - TotalAmount):F2}";
                    if (FinalPrice < TotalAmount) return $"Refund: ₹{(TotalAmount - FinalPrice):F2}";
                    return "Payment Complete";
                }
                return "Pending";
            }
        }

        public string PaidStatus => PaidAmount >= (TotalAmount ?? 0) ? "Paid" : "Pending";
    }

    public class PaymentDetail
    {
        public int PaymentId { get; set; }
        public decimal? Amount { get; set; }
        public string Method { get; set; }
        public string TransactionId { get; set; }
        public DateTime? PaymentDate { get; set; }
    }
}
