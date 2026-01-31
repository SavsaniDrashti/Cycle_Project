using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Data.Entity.Infrastructure;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using Cycle_Project.Models;
using Cycle_Project.Models.ViewModels;

namespace CycleOnRent.Controllers
{
    public class CyclesController : Controller
    {
        CycleOnRentDBEntities db = new CycleOnRentDBEntities();

        public ActionResult MyCycles()
        {
            if (Session["UserId"] == null)
                return RedirectToAction("Login", "Account");

            int ownerId = Convert.ToInt32(Session["UserId"]);

            var cycles = db.Cycles
                           .Where(c => c.OwnerId == ownerId)
                           .Include(c => c.CycleAvailabilities)
                           .Include(c => c.RentalRequests)
                           .OrderByDescending(c => c.CreatedDate)
                           .ToList();

            return View(cycles);
        }

        // GET: Add cycle
        public ActionResult Add() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Add(Cycle model, HttpPostedFileBase ImageFile)
        {
            if (Session["UserId"] == null)
                return RedirectToAction("Login", "Account");

            model.OwnerId = Convert.ToInt32(Session["UserId"]);
            model.CreatedDate = DateTime.Now;

            var imgPath = SaveCycleImage(ImageFile);
            if (!string.IsNullOrEmpty(imgPath))
                model.ImagePath = imgPath;

            db.Cycles.Add(model);
            db.SaveChanges();

            return RedirectToAction("MyCycles");
        }

        // GET: Edit cycle
        public ActionResult Edit(int id)
        {
            var cycle = db.Cycles.Find(id);
            if (cycle == null) return HttpNotFound();
            return View(cycle);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(Cycle model, HttpPostedFileBase ImageFile)
        {
            var cycle = db.Cycles.Find(model.CycleId);
            if (cycle == null) return HttpNotFound();

            cycle.CycleName = model.CycleName;
            cycle.CycleType = model.CycleType;
            cycle.PricePerHour = model.PricePerHour;
            cycle.Description = model.Description;

            var imgPath = SaveCycleImage(ImageFile);
            if (!string.IsNullOrEmpty(imgPath))
                cycle.ImagePath = imgPath;

            db.SaveChanges();
            return RedirectToAction("MyCycles");
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(int id)
        {
            var cycle = db.Cycles
                          .Include("CycleAvailabilities.Rentals")
                          .Include("RentalRequests")
                          .FirstOrDefault(c => c.CycleId == id);

            if (cycle == null)
            {
                TempData["Error"] = "Cycle not found";
                return RedirectToAction("MyCycles");
            }

            // Delete rentals first
            foreach (var slot in cycle.CycleAvailabilities.ToList())
            {
                foreach (var rental in slot.Rentals.ToList())
                {
                    db.Rentals.Remove(rental);
                }

                // Remove RentalRequests associated with this slot
                var requests = cycle.RentalRequests.Where(r => r.AvailabilityId == slot.AvailabilityId).ToList();
                foreach (var req in requests)
                {
                    db.RentalRequests.Remove(req);
                }

                db.CycleAvailabilities.Remove(slot);
            }

            // Delete any remaining RentalRequests not linked to availability
            foreach (var req in cycle.RentalRequests.ToList())
            {
                db.RentalRequests.Remove(req);
            }

            db.Cycles.Remove(cycle);
            db.SaveChanges();

            TempData["Success"] = "Cycle deleted successfully";
            return RedirectToAction("MyCycles");
        }





        public ActionResult ViewBookings(int? cycleId)
        {
            if (cycleId == null)
                return RedirectToAction("MyCycles");

            var cycle = db.Cycles
               .Include(c => c.CycleAvailabilities)
               .FirstOrDefault(c => c.CycleId == cycleId);

            if (cycle == null)
                return RedirectToAction("MyCycles");

            var bookings = new List<BookingViewModel>();

            foreach (var availability in cycle.CycleAvailabilities)
            {
                var requests = db.RentalRequests
                                 .Include(r => r.User)
                                 .Where(r => r.AvailabilityId == availability.AvailabilityId)
                                 .ToList();

                foreach (var request in requests)
                {
                    var rental = db.Rentals
                                   .Include(r => r.Payments)
                                   .FirstOrDefault(r => r.AvailabilityId == availability.AvailabilityId
                                                      && r.RenterId == request.UserId);

                    var payments = rental?.Payments.Select(p => new PaymentDetail
                    {
                        PaymentId = p.PaymentId,
                        Amount = p.Amount,
                        Method = p.Method,
                        TransactionId = p.TransactionId,
                        PaymentDate = p.PaymentDate
                    }).ToList() ?? new List<PaymentDetail>();

                    bookings.Add(new BookingViewModel
                    {
                        CycleId = cycle.CycleId,
                        CycleName = cycle.CycleName,
                        PricePerHour = cycle.PricePerHour,
                        Description = cycle.Description,

                        RequestId = request.RequestId,
                        RequestDate = request.RequestDate,
                        VendorApproved = request.VendorApproved,
                        IsPaid = request.IsPaid,

                        UserFullName = request.User.FullName,
                        UserEmail = request.User.Email,
                        UserPhone = request.User.Phone,

                        AvailableFrom = availability.AvailableFrom,
                        AvailableTo = availability.AvailableTo,

                        StartTime = rental?.StartTime,
                        EndTime = rental?.EndTime,
                        TotalMinutes = rental?.TotalMinutes,
                        FinalPrice = rental?.FinalPrice,
                        TotalAmount = rental?.TotalAmount,
                        PaidAmount = payments.Sum(p => p.Amount) ?? 0,
                        Payments = payments
                    });
                }
            }

            return View(bookings);

        }





        // AJAX: Approve booking
        [HttpPost]
        public ActionResult ApproveBookingAjax(int requestId)
        {
            var request = db.RentalRequests.Find(requestId);
            if (request == null)
                return Json(new { success = false, message = "Request not found" });

            var cycle = db.Cycles.Find(request.CycleId);
            if (cycle == null)
                return Json(new { success = false, message = "Cycle not found" });

            request.VendorApproved = true;
            request.RequestStatus = "Approved";

            // CREATE RENTAL ENTRY
            var rental = new Rental
            {
                RenterId = request.UserId,
                CycleId = request.CycleId,
                AvailabilityId = request.AvailabilityId,
                TotalAmount = cycle.PricePerHour,
                Status = "ApprovedByVendor",
                PaymentStatus = "Pending",
                CreatedDate = DateTime.Now
            };

            db.Rentals.Add(rental);
            db.SaveChanges();

            return Json(new { success = true, message = "Booking Approved" });
        }

        // AJAX: Reject booking
        [HttpPost]
        public JsonResult RejectBookingAjax(int requestId)
        {
            var req = db.RentalRequests.Find(requestId);
            if (req == null)
                return Json(new { success = false, message = "Request not found" });

            req.VendorApproved = false;
            req.RequestStatus = "Rejected";

            var slot = db.CycleAvailabilities.Find(req.AvailabilityId);
            if (slot != null)
                slot.IsBooked = false;

            db.Notifications.Add(new Notification
            {
                UserId = req.UserId,
                Title = "Booking Rejected",
                Message = $"Your request #{req.RequestId} has been rejected.",
                IsRead = false
            });

            db.SaveChanges();
            return Json(new { success = true, status = "Rejected" });
        }

        // AJAX: Pay booking
        [HttpPost]
        public JsonResult PayBookingAjax(int requestId)
        {
            var request = db.RentalRequests.Find(requestId);
            if (request == null)
                return Json(new { success = false, message = "Request not found" });

            // Mark as paid
            request.IsPaid = true;

            var rental = db.Rentals.FirstOrDefault(r => r.AvailabilityId == request.AvailabilityId);
            if (rental != null)
            {
                rental.PaymentStatus = "Paid";

                db.Payments.Add(new Payment
                {
                    RentalId = rental.RentalId,
                    Amount = rental.TotalAmount,
                    Method = "Manual",
                    TransactionId = Guid.NewGuid().ToString().Substring(0, 12),
                    PaymentDate = DateTime.Now
                });
            }

            db.SaveChanges();

            return Json(new { success = true, status = "Paid" });
        }

        // Helper method: Save uploaded cycle image
        private string SaveCycleImage(HttpPostedFileBase file)
        {
            if (file == null || file.ContentLength == 0)
                return null;

            string uploadDir = Server.MapPath("~/Uploads/Cycles/");
            if (!Directory.Exists(uploadDir))
                Directory.CreateDirectory(uploadDir);

            string fileName = Guid.NewGuid() + Path.GetExtension(file.FileName);
            string path = Path.Combine(uploadDir, fileName);
            file.SaveAs(path);

            return "/Uploads/Cycles/" + fileName;
        }
    }
}
