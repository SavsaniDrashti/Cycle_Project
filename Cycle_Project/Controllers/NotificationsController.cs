using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using Cycle_Project.Models;

namespace Cycle_Project.Controllers
{
    public class NotificationsController : Controller
    {


        CycleOnRentDBEntities db = new CycleOnRentDBEntities();

        // 🔔 Notification List
        public ActionResult Index()
        {
            int userId = Convert.ToInt32(Session["UserId"]);

            var list = db.Notifications

                         .Where(n => n.UserId == userId)
                         .OrderByDescending(n => n.CreatedDate)
                         .ToList();

            return View(list);
        }

        // ⚡ AJAX: Mark notification as read
        [HttpPost]
        public JsonResult MarkRead(int id)
        {
            var n = db.Notifications.FirstOrDefault(x => x.NotificationId == id);
            if (n != null)
            {
                n.IsRead = true;
                db.SaveChanges();
            }
            return Json(true);
        }

        // GET: /Notifications/LatestNotification
        public JsonResult LatestNotification()
        {
            int currentUserId = Convert.ToInt32(Session["UserId"]); // get current user
            var notif = db.Notifications
                          .Where(n => n.UserId == currentUserId && (n.IsRead == null || n.IsRead == false))
                          .OrderByDescending(n => n.CreatedDate)
                          .FirstOrDefault();

            if (notif != null)
            {
                return Json(new
                {
                    notif.NotificationId,
                    notif.Title,
                    notif.Message
                }, JsonRequestBehavior.AllowGet);
            }

            return Json(null, JsonRequestBehavior.AllowGet);
        }

        // GET: /Notifications/UnreadCount
        public JsonResult UnreadCount()
        {
            int currentUserId = Convert.ToInt32(Session["UserId"]);
            int count = db.Notifications
                          .Count(n => n.UserId == currentUserId && (n.IsRead == null || n.IsRead == false));
            return Json(count, JsonRequestBehavior.AllowGet);
        }

        // Mark all as read
        public JsonResult MarkAllRead()
        {
            int currentUserId = Convert.ToInt32(Session["UserId"]);
            var notifs = db.Notifications
                           .Where(n => n.UserId == currentUserId && (n.IsRead == null || n.IsRead == false))
                           .ToList();

            foreach (var n in notifs)
            {
                n.IsRead = true;
            }

            db.SaveChanges();
            return Json(true, JsonRequestBehavior.AllowGet);
        }
    }
}