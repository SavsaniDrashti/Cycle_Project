using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using Cycle_Project.Models;

namespace Cycle_Project.Controllers
{
    public class ReviewsController : Controller
    {
        private readonly CycleOnRentDBEntities db = new CycleOnRentDBEntities();

        // GET
        public ActionResult AddReview(int rentalId)
        {
            int userId = (int)Session["UserId"];

            // Prevent duplicate review
            var existing = db.Reviews
                .FirstOrDefault(r => r.RentalId == rentalId && r.UserId == userId);

            if (existing != null)
            {
                TempData["msg"] = "You have already reviewed this ride.";
                return RedirectToAction("RideSummary", "Rentals", new { id = rentalId });
            }

            ViewBag.RentalId = rentalId;
            return View();
        }

        // POST
        [HttpPost]
        public ActionResult AddReview(Review model)
        {
            model.UserId = (int)Session["UserId"];
            model.CreatedDate = DateTime.Now;

            db.Reviews.Add(model);
            db.SaveChanges();

            TempData["msg"] = "Thank you for your review!";
            return RedirectToAction("RideSummary", "Rentals", new { id = model.RentalId });
        }
    }
}