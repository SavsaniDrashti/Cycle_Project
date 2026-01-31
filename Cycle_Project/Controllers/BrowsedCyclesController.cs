using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using Cycle_Project.Models;

namespace CycleOnRent.Controllers
{
    public class BrowsedCyclesController : Controller
    {
        CycleOnRentDBEntities db = new CycleOnRentDBEntities();

        // Browse all cycles
        public ActionResult Index()
        {
            var cycles = db.Cycles
                           .Include("CycleAvailabilities")
                           .Include("RentalRequests")
                           .ToList();
            return View(cycles);
        }

        // Rent page (GET)
        public ActionResult Rent(int cycleId)
        {
            if (Session["UserId"] == null)
                return RedirectToAction("Login", "Account");

            var cycle = db.Cycles.Find(cycleId);
            if (cycle == null) return HttpNotFound();

            // Get available slots
            var availableSlots = db.CycleAvailabilities
                .Where(a => a.CycleId == cycleId && (a.IsBooked == false))
                .OrderBy(a => a.AvailableFrom)
                .ToList();

            ViewBag.Cycle = cycle;
            return View(availableSlots);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Rent(int cycleId, int availabilityId)
        {
            if (Session["UserId"] == null)
                return RedirectToAction("Login", "Account");

            int userId = Convert.ToInt32(Session["UserId"]);
            var cycle = db.Cycles.Find(cycleId);
            var slot = db.CycleAvailabilities.Find(availabilityId);

            if (cycle == null || slot == null) return HttpNotFound();

            RentalRequest request = new RentalRequest
            {
                CycleId = cycleId,
                UserId = userId,
                AvailabilityId = availabilityId,
                BookingFrom = slot.AvailableFrom,
                BookingTo = slot.AvailableTo,
                VendorApproved = null,  // pending
                IsPaid = false,
                CreatedDate = DateTime.Now
            };

            slot.IsBooked = true;

            db.RentalRequests.Add(request);
            db.SaveChanges();

            TempData["Success"] = "Rental request sent. Awaiting vendor approval.";
            return RedirectToAction("Index");
        }

        // Cycle details
        public ActionResult Details(int id)
        {
            try
            {
                var cycle = db.Cycles
                    .Include(c => c.CycleAvailabilities)
                    .Include(c => c.RentalRequests)
                    .SingleOrDefault(c => c.CycleId == id);

                if (cycle == null)
                    return HttpNotFound();

                return View(cycle);
            }
            catch (Exception ex)
            {
                return Content(ex.InnerException?.InnerException?.Message ?? ex.Message);
            }
        }



        [HttpGet]
        public JsonResult GetUserRentalsStatus(int userId)
        {
            // Fetch rentals first
            var rentalsFromDb = db.RentalRequests
                .Where(r => r.UserId == userId)
                .Include("Cycle")
                .ToList(); // in-memory


            var rentals = rentalsFromDb.Select(r => new
            {
                Id = r.RequestId,                  // replace with your PK
                r.CycleId,
                r.FinalPrice,
                RefundAmount = r.RefundAmount, 
                Status = r.IsRideStarted
                            ? "Ride Started"
                            : r.IsRideCompleted
                                ? "Completed"
                                : "Pending"
            }).ToList();

            return Json(rentals, JsonRequestBehavior.AllowGet);
        }

        public JsonResult GetUserCompletedRentals(int userId)
        {
            var rentals = db.RentalRequests
                .Where(rr =>
                    rr.UserId == userId &&
                    rr.Rental != null &&
                    rr.Rental.Status == "Completed" &&
                    rr.Rental.TotalAmount > 0
                )
                .Select(rr => new
                {
                    rr.Rental.RentalId,
                    rr.Rental.CycleId,
                    HasReview = db.Reviews.Any(r => r.RentalId == rr.Rental.RentalId)
                })
                .ToList();

            return Json(rentals, JsonRequestBehavior.AllowGet);
        }




    }
}
