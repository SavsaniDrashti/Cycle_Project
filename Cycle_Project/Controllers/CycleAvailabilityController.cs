using System;
using System.Linq;
using System.Web.Mvc;
using Cycle_Project.Models;


namespace CycleOnRent.Controllers
{
    public class CycleAvailabilityController : Controller
    {
        private CycleOnRentDBEntities db = new CycleOnRentDBEntities();


        public ActionResult Add(int cycleId)
        {
            var cycle = db.Cycles.Find(cycleId);
            if (cycle == null) return HttpNotFound();

            ViewBag.CycleId = cycleId;
            ViewBag.CycleName = cycle.CycleName;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Add(CycleAvailability availability)
        {
            if (ModelState.IsValid)
            {
                availability.IsBooked = false;
                db.CycleAvailabilities.Add(availability);
                db.SaveChanges();
                return RedirectToAction("MyCycles", "Cycles");
            }
            return View(availability);
        }

        public ActionResult Edit(int id)
        {
            var availability = db.CycleAvailabilities.Find(id);
            if (availability == null) return HttpNotFound();

            // FIX: create dropdown list
            ViewBag.CycleId = new SelectList(db.Cycles.ToList(), "CycleId", "CycleName", availability.CycleId);

            return View(availability);
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(CycleAvailability availability)
        {
            if (ModelState.IsValid)
            {
                db.Entry(availability).State = System.Data.Entity.EntityState.Modified;
                db.SaveChanges();
                return RedirectToAction("Index", "Cycles");
            }

            // If model invalid → rebuild dropdown again
            ViewBag.CycleId = new SelectList(db.Cycles.ToList(), "CycleId", "CycleName", availability.CycleId);
            return View(availability);
        }



        public ActionResult Delete(int id)
        {
            var availability = db.CycleAvailabilities.Find(id);
            if (availability == null) return HttpNotFound();

            db.CycleAvailabilities.Remove(availability);
            db.SaveChanges();

            return RedirectToAction("Index", "Cycles");
        }
    }
}
