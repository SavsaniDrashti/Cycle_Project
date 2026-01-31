using System;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using Cycle_Project.Models;

namespace CycleOnRent.Controllers
{
    public class AccountController : Controller
    {
        private CycleOnRentDBEntities db = new CycleOnRentDBEntities();

        // ----------------- REGISTER -----------------
        public ActionResult Register()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Register(User model, HttpPostedFileBase ImageFile)
        {
            if (!ModelState.IsValid)
                return View(model);

            if (db.Users.Any(u => u.Email == model.Email))
            {
                ViewBag.Error = "Email already registered";
                return View(model);
            }

            model.CreatedDate = DateTime.Now;

            // Default image or uploaded image
            if (ImageFile != null && ImageFile.ContentLength > 0)
            {
                string folder = Server.MapPath("~/Uploads/Profile/");
                if (!Directory.Exists(folder))
                    Directory.CreateDirectory(folder);

                string fileName = Guid.NewGuid().ToString() + Path.GetExtension(ImageFile.FileName);
                string path = Path.Combine(folder, fileName);
                ImageFile.SaveAs(path);

                model.ProfileImage = "~/Uploads/Profile/" + fileName;
            }
            else
            {
                model.ProfileImage = "~/Uploads/Profile/default.png";
            }

            db.Users.Add(model);
            db.SaveChanges();

            return RedirectToAction("Login");
        }

        // ----------------- LOGIN -----------------
        public ActionResult Login()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Login(string Email, string Password)
        {
            var user = db.Users.FirstOrDefault(
                u => u.Email == Email && u.Password == Password
            );

            if (user == null)
            {
                ViewBag.Error = "Invalid email or password";
                return View();
            }

            Session["UserId"] = user.UserId;
            Session["UserName"] = user.FullName;
            Session["ProfileImage"] = user.ProfileImage;

            return RedirectToAction("Index", "BrowsedCycles");
        }

        public ActionResult Logout()
        {
            Session.Clear();
            return RedirectToAction("Login");
        }

        // ----------------- PROFILE -----------------
        public ActionResult Profile()
        {
            if (Session["UserId"] == null)
                return RedirectToAction("Login");

            int userId = Convert.ToInt32(Session["UserId"]);
            var user = db.Users.Find(userId);

            return View(user);
        }

        // ----------------- EDIT PROFILE -----------------
        [HttpGet]
        public ActionResult EditProfile()
        {
            if (Session["UserId"] == null)
                return RedirectToAction("Login");

            int userId = Convert.ToInt32(Session["UserId"]);
            var user = db.Users.Find(userId);

            return View(user);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult EditProfile(User model, HttpPostedFileBase ImageFile)
        {
            var user = db.Users.Find(model.UserId);
            if (user == null) return HttpNotFound();

            user.FullName = model.FullName;
            user.Phone = model.Phone;
            user.Address = model.Address;

            if (ImageFile != null && ImageFile.ContentLength > 0)
            {
                string folder = Server.MapPath("~/Uploads/Profile/");
                if (!Directory.Exists(folder))
                    Directory.CreateDirectory(folder);

                string fileName = Path.GetFileName(ImageFile.FileName);
                string path = Path.Combine(folder, fileName);
                ImageFile.SaveAs(path);

                user.ProfileImage = "~/Uploads/Profile/" + fileName;
                Session["ProfileImage"] = user.ProfileImage;
            }

            db.SaveChanges();

            if (Request.IsAjaxRequest())
                return Json(new { success = true, imageUrl = user.ProfileImage });

            return RedirectToAction("Profile");
        }

    }
}
