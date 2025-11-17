using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace QLPhongKham.Controllers
{
    public class PartialViewController : Controller
    {
        //
        // GET: /PartialView/

        public ActionResult Index()
        {
            return View();
        }
        public ActionResult Header()
        {
            return PartialView();
        }
        //public ActionResult Sliders()
        //{
        //    return PartialView();
        //}

        public ActionResult Footer()
        {
            return PartialView();
        }
    }

}
