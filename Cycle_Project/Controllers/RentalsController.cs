using System;
using System.Linq;
using System.Web.Mvc;
using System.Data.Entity;
using Cycle_Project.Models;

namespace CycleOnRent.Controllers
{
    public class RentalsController : Controller
    {
        public CycleOnRentDBEntities db = new CycleOnRentDBEntities();

        // SHOW AVAILABLE SLOTS
        public ActionResult Rent(int cycleId)
        {
            if (Session["UserId"] == null)
                return RedirectToAction("Login", "Account");

            var cycle = db.Cycles.Find(cycleId);
            if (cycle == null) return HttpNotFound();

            var availableSlots = db.CycleAvailabilities
                .Where(a => a.CycleId == cycleId && (a.IsBooked == false || a.IsBooked == null))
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

            if (cycle == null || slot == null)
                return HttpNotFound();

            if (slot.IsBooked == true)
            {
                TempData["Error"] = "Selected slot is no longer available.";
                return RedirectToAction("Rent", new { cycleId });
            }

            // Create rental request
            var request = new RentalRequest
            {
                CycleId = cycleId,
                UserId = userId,
                AvailabilityId = availabilityId,
                RequestStatus = "Pending",
                VendorApproved = null,
                IsPaid = false,
                RequestDate = DateTime.Now
            };

            db.RentalRequests.Add(request);

            // Optional: notify vendor
            db.Notifications.Add(new Notification
            {
                UserId = slot.Cycle.OwnerId,
                Title = "New Rental Request",
                Message = $"User #{userId} requested to rent '{cycle.CycleName}'",
                IsRead = false
            });

            db.SaveChanges();

            TempData["msg"] = "Your rental request has been sent to the vendor! Please wait for approval.";
            return RedirectToAction("Index", "BrowsedCycles");
        }



        public ActionResult Payment(int rentalId)
        {
            var rental = db.Rentals.Find(rentalId);
            if (rental == null)
                return HttpNotFound();

            if (rental.Status != "ApprovedByVendor")
                return Content("Vendor has not approved your request yet!");

            return View(rental);
        }

       
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ConfirmPayment(int rentalId, string paymentMethod)
        {
            var rental = db.Rentals.Find(rentalId);
            if (rental == null)
                return HttpNotFound();

            var payment = new Payment
            {
                RentalId = rentalId,
                Amount = rental.TotalAmount,
                Method = paymentMethod,
                TransactionId = Guid.NewGuid().ToString().Substring(0, 12),
                PaymentDate = DateTime.Now
            };

            db.Payments.Add(payment);

            // Update rental status
            rental.PaymentStatus = "Paid";
            rental.PaymentMethod = paymentMethod;
            rental.Status = "Confirmed";

            // Mark slot booked
            var slot = db.CycleAvailabilities.Find(rental.AvailabilityId);
            slot.IsBooked = true;

            var rentalRequest = db.RentalRequests.FirstOrDefault(r => r.AvailabilityId == rental.AvailabilityId);
            if (rentalRequest != null)
            {
                rentalRequest.IsPaid = true;
            }

            db.SaveChanges();

            return RedirectToAction("Success", new { rentalId });
        }

        public ActionResult Success(int rentalId)
        {
            var rental = db.Rentals.Find(rentalId);
            if (rental == null)
                return HttpNotFound();

            return View(rental);
        }

        public ActionResult StartRide(int id)
        {
            var rental = db.Rentals.Find(id);
            if (rental == null || rental.PaymentStatus != "Paid")
                return RedirectToAction("Index", "Home");

            if (rental.StartTime == null)
            {
                rental.StartTime = DateTime.Now;
                rental.Status = "Ride Started";

                var vendor = db.Users.Find(rental.Cycle.OwnerId);
                rental.CurrentLat = vendor.Latitude ?? 23.0225;  // fallback
                rental.CurrentLng = vendor.Longitude ?? 72.5714;

                db.SaveChanges();
            }

            return RedirectToAction("LiveRide", new { id });
        }

        public ActionResult LiveRide(int id)
        {
            var rental = db.Rentals.Find(id);
            if (rental == null)
                return HttpNotFound();

            return View(rental);
        }

        public JsonResult GetLocation(int rentalId)
        {
            var rental = db.Rentals.Find(rentalId);
            if (rental == null) return Json(new { Lat = (double?)null, Lng = (double?)null }, JsonRequestBehavior.AllowGet);

            return Json(new
            {
                Lat = rental.CurrentLat,
                Lng = rental.CurrentLng
            }, JsonRequestBehavior.AllowGet);
        }


        [HttpPost]
        public JsonResult UpdateUserLocation(int userId, double lat, double lng)
        {
            var user = db.Users.Find(userId);
            if (user != null)
            {
                user.Latitude = lat;
                user.Longitude = lng;
                db.SaveChanges();
            }
            return Json(new { success = true });
        }

        public JsonResult GetUserLocation(int userId)
        {
            var user = db.Users.Find(userId);
            if (user == null) return Json(new { Lat = (double?)null, Lng = (double?)null }, JsonRequestBehavior.AllowGet);

            return Json(new { Lat = user.Latitude, Lng = user.Longitude }, JsonRequestBehavior.AllowGet);
        }

        [HttpPost]
        public JsonResult StopRide(int rentalId, double endLat, double endLng)
        {
            try
            {
                // 1️⃣ Fetch rental with cycle
                var rental = db.Rentals.Include("Cycle")
                                       .Include("User")
                                       .FirstOrDefault(r => r.RentalId == rentalId);

                if (rental == null || rental.StartTime == null)
                    return Json(new { success = false, message = "Invalid rental" });

                // 2️⃣ Get the cycle availability slot that was booked for this rental
                // Assuming rental has CycleAvailabilityId foreign key
                var availability = db.CycleAvailabilities
                                     .FirstOrDefault(a => a.CycleId == rental.CycleId);

                if (availability == null)
                    return Json(new { success = false, message = "Slot not found" });

                // 3️⃣ Stop ride
                rental.EndTime = DateTime.Now;
                rental.CurrentLat = endLat;
                rental.CurrentLng = endLng;
                rental.Status = "Completed";

                double rideMinutes = Math.Ceiling((rental.EndTime.Value - rental.StartTime.Value).TotalMinutes);
                rental.TotalMinutes = (int)rideMinutes;

                decimal pricePerHour = rental.Cycle?.PricePerHour ?? 0;
                decimal pricePerMinute = pricePerHour / 60;

                double slotMinutes = (availability.AvailableTo - availability.AvailableFrom).TotalMinutes;

                decimal finalPrice = (decimal)slotMinutes * pricePerMinute;
                decimal extraCharge = 0;
                decimal refund = 0;

                if (rideMinutes > slotMinutes)
                {
                    extraCharge = (decimal)(rideMinutes - slotMinutes) * pricePerMinute;
                    finalPrice += extraCharge;
                }
                else if (rideMinutes < slotMinutes)
                {
                    refund = (decimal)(slotMinutes - rideMinutes) * pricePerMinute;
                    finalPrice -= refund;
                }

                rental.FinalPrice = Math.Round(finalPrice, 2);
                rental.RefundAmount = Math.Round(refund, 2);
                rental.TotalAmount = rental.FinalPrice;

                // 4️⃣ Mark slot as booked/used
                availability.IsBooked = true;

                db.SaveChanges();

                return Json(new
                {
                    success = true,
                    totalMinutes = rental.TotalMinutes,
                    slotMinutes = slotMinutes,
                    extraCharge = Math.Round(extraCharge, 2),
                    refund = rental.RefundAmount,
                    finalPrice = rental.FinalPrice
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        public ActionResult RideSummary(int id)
        {
            // ✅ Load rental including user and cycle
            var rental = db.Rentals
                           .Include(r => r.Cycle)
                           .Include(r => r.User)
                           .FirstOrDefault(r => r.RentalId == id);

            if (rental == null)
                return HttpNotFound();

            return View(rental);
        }



        public ActionResult History(string status = "All")
        {
            int userId = (int)Session["UserId"];

            var rentals = db.Rentals
                            .Include(r => r.Cycle)
                            .Include(r => r.User)
                            .Where(r => r.User.UserId == userId);

            if (status != "All")
            {
                rentals = rentals.Where(r => r.Status == status);
            }

            ViewBag.SelectedStatus = status;

            return View(rentals
                .OrderByDescending(r => r.CreatedDate)
                .ToList());
        }



        [HttpPost]
        public JsonResult UpdateLocation(int rentalId, double lat, double lng)
        {
            int userId = Convert.ToInt32(Session["UserId"]);

            var user = db.Users.Find(userId);
            if (user != null)
            {
                user.Latitude = lat;
                user.Longitude = lng;
                db.SaveChanges();
            }

            return Json(new { success = true });    
        }

  


        public JsonResult GetNearbyCycles(double lat, double lng)
        {
            double radiusKm = 2; // 2 KM radius

            var cycles = db.Cycles
                .Include(c => c.User) // Vendor
                .Where(c =>
                    c.User != null &&
                    c.User.Latitude != null &&
                    c.User.Longitude != null
                )
                .AsEnumerable() // 🔴 VERY IMPORTANT
                .Select(c => new
                {
                    c.CycleId,
                    c.CycleName,
                    Lat = c.User.Latitude.Value,
                    Lng = c.User.Longitude.Value,
                    Distance = GetDistance(
                        lat, lng,
                        c.User.Latitude.Value,
                        c.User.Longitude.Value
                    )
                })
                .Where(c => c.Distance <= radiusKm)
                .OrderBy(c => c.Distance)
                .ToList();

            return Json(cycles, JsonRequestBehavior.AllowGet);
        }


        private double GetDistance(double lat1, double lon1, double lat2, double lon2)
        {
            double R = 6371; // KM
            double dLat = (lat2 - lat1) * Math.PI / 180;
            double dLon = (lon2 - lon1) * Math.PI / 180;

            double a =
                Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(lat1 * Math.PI / 180) *
                Math.Cos(lat2 * Math.PI / 180) *
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2);

            double c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
            return R * c;
        }

    }
}
