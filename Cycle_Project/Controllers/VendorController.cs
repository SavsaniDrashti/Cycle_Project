using System;
using System.Linq;
using System.Web.Mvc;
using Cycle_Project.Models;

namespace CycleOnRent.Controllers
{
    public class VendorController : Controller
    {
        public CycleOnRentDBEntities db = new CycleOnRentDBEntities();

        // Vendor rental requests dashboard
        public ActionResult MyRentalRequest()
        {
            int vendorId = Convert.ToInt32(Session["UserId"]);

            var requests = db.RentalRequests
                .Join(db.Cycles,
                      r => r.CycleId,
                      c => c.CycleId,
                      (r, c) => new { r, c })
                .Where(x => x.c.OwnerId == vendorId)
                .Select(x => new RentalRequestVM
                {
                    RequestId = x.r.RequestId,
                    CycleId = x.r.CycleId,
                    UserId = x.r.UserId,
                    AvailabilityId = x.r.AvailabilityId,
                    RequestStatus = x.r.RequestStatus,
                    BookingFrom = x.r.BookingFrom,
                    BookingTo = x.r.BookingTo,
                    VendorApproved = x.r.VendorApproved,
                    IsPaid = x.r.IsPaid,
                    CreatedDate = x.r.CreatedDate
                })
                .ToList();

            return View(requests);
        }

        // Approve via AJAX
        [HttpPost]
        public JsonResult ApproveRequestAjax(int requestId)
        {
            var req = db.RentalRequests.Find(requestId);
            if (req == null)
                return Json(new { success = false, message = "Request not found" });

            req.VendorApproved = true;
            req.RequestStatus = "Approved";

            var slot = db.CycleAvailabilities.Find(req.AvailabilityId);
            if (slot != null)
                slot.IsBooked = true;

            db.Notifications.Add(new Notification
            {
                UserId = req.UserId,
                Title = "Request Approved",
                Message = $"Your rental request #{req.RequestId} has been approved.",
                IsRead = false
            });

            db.SaveChanges();
            return Json(new { success = true, status = "Approved" });
        }

        // Reject via AJAX
        [HttpPost]
        public JsonResult RejectRequestAjax(int requestId)
        {
            var req = db.RentalRequests.Find(requestId);
            if (req == null)
                return Json(new { success = false, message = "Request not found" });

            req.VendorApproved = false;
            req.RequestStatus = "Rejected";

            db.Notifications.Add(new Notification
            {
                UserId = req.UserId,
                Title = "Request Rejected",
                Message = $"Your rental request #{req.RequestId} has been rejected.",
                IsRead = false
            });

            db.SaveChanges();
            return Json(new { success = true, status = "Rejected" });
        }
    }
}
