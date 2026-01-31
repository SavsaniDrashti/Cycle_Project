using System;

namespace Cycle_Project.Models
{
    public class RideSummaryViewModel
    {
        public Rental Rental { get; set; }                // original Rental
        public RentalRequest RentalRequest { get; set; }  // original RentalRequest

        // Expose properties for convenience in the view
        public int RentalId => Rental?.RentalId ?? 0;
        public User User => Rental?.User;                 // assumes Rental has a User
        public Cycle Cycle => Rental?.Cycle;             // assumes Rental has a Cycle
        public DateTime? StartTime => Rental?.StartTime;
        public DateTime? EndTime => Rental?.EndTime;
        public double TotalMinutes => Rental?.TotalMinutes ?? 0;
        public decimal? TotalAmount => Rental?.TotalAmount;
        public string Status => Rental?.Status ?? "Pending";
    }
}
