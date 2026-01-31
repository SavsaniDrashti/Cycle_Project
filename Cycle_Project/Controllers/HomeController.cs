using System;
using System.Linq;
using System.Web.Mvc;
using Cycle_Project.Models; // Make sure to include your DB context

namespace Cycle_Project.Controllers
{
    public class HomeController : Controller
    {
        CycleOnRentDBEntities db = new CycleOnRentDBEntities();

        public ActionResult Index()
        {
            SetWalletBalance();
            return View();
        }

        public ActionResult About()
        {
            SetWalletBalance();
            ViewBag.Message = "Your application description page.";
            return View();
        }

        public ActionResult Contact()
        {
            SetWalletBalance();
            ViewBag.Message = "Your contact page.";
            return View();
        }

        // Helper method to set wallet balance
        private void SetWalletBalance()
        {
            if (Session["UserId"] != null)
            {
                int userId = Convert.ToInt32(Session["UserId"]);
                var wallet = db.Wallets.FirstOrDefault(w => w.UserId == userId);
                ViewBag.WalletBalance = wallet?.Balance ?? 0;
            }
        }
    }
}
