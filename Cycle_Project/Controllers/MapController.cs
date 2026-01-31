using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using Cycle_Project.Models;
using System.Data.Entity;

namespace CycleOnRent.Controllers
{
    public class MapController : Controller
    {
        CycleOnRentDBEntities db = new CycleOnRentDBEntities();

        public ActionResult UserMap(int? rentalId)
        {
            if (rentalId != null)
            {
                var rental = db.Rentals.Find(rentalId.Value);
                if (rental == null)
                    return HttpNotFound();

                return View(rental); // live ride map
            }

            return View(); // nearby cycles map
        }

        public ActionResult LiveRideMap(int rentalId)
        {
            var rental = db.Rentals.Find(rentalId);
            if (rental == null)
                return HttpNotFound();

            return View(rental);
        }

        public JsonResult GetNearbyCycles(double lat, double lng)
        {
            var now = DateTime.Now;

            var cycles = db.CycleAvailabilities
                .Include("Cycle")
                .Include("Cycle.User")
                .Where(ca =>
                    ca.IsBooked == false &&
                    ca.AvailableFrom <= now &&
                    ca.AvailableTo >= now &&
                    ca.Cycle != null &&
                    ca.Cycle.User != null &&
                    ca.Cycle.User.Latitude.HasValue &&
                    ca.Cycle.User.Longitude.HasValue
                )
                .AsEnumerable() // distance calculation
                .Select(ca => new
                {
                    ca.Cycle.CycleId,
                    ca.Cycle.CycleName,
                    VendorName = ca.Cycle.User.FullName,
                    Lat = ca.Cycle.User.Latitude.Value,
                    Lng = ca.Cycle.User.Longitude.Value,
                    Distance = GetDistance(
                        lat, lng,
                        ca.Cycle.User.Latitude.Value,
                        ca.Cycle.User.Longitude.Value
                    )
                })
                .Where(x => x.Distance <= 10)
                .OrderBy(x => x.Distance)
                .ToList();

            return Json(cycles, JsonRequestBehavior.AllowGet);
        }




        private double GetDistance(double lat1, double lon1, double lat2, double lon2)
        {
            double R = 6371; // Earth radius (KM)

            var dLat = (lat2 - lat1) * Math.PI / 180;
            var dLon = (lon2 - lon1) * Math.PI / 180;

            var a =
                Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(lat1 * Math.PI / 180) *
                Math.Cos(lat2 * Math.PI / 180) *
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2);

            var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));

            return R * c;
        }


        // VENDOR MAP
        public ActionResult VendorMap()
        {
            int vendorId = Convert.ToInt32(Session["UserId"]);

            var cycles = db.Cycles
                .Where(c => c.OwnerId == vendorId)
                .ToList();

            return View("Index", cycles);
        }


    }
}