using System;
using System.Data;
using BraemerLegacy.Common;
using BraemerLegacy.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace BraemerLegacy.Web.Controllers
{
    public class AccountController : BaseController
    {
        protected override bool RequiresLogin { get { return false; } }

        [HttpGet]
        public IActionResult Login(string ReturnUrl)
        {
            ViewBag.ReturnUrl = ReturnUrl;
            return View();
        }

        [HttpPost]
        public IActionResult Login(string UserName, string Password, string ReturnUrl)
        {
            if (string.IsNullOrEmpty(UserName) || string.IsNullOrEmpty(Password))
            {
                ViewBag.Error = "Please enter your user name and password.";
                return View();
            }

            DataRow user = UserDAL.Authenticate(UserName.Trim().ToLower(), Password);
            if (user == null)
            {
                Logger.Warn("Failed login for " + UserName + " from " + HttpContext.Connection.RemoteIpAddress);
                ViewBag.Error = "Invalid user name or password.";
                ViewBag.ReturnUrl = ReturnUrl;
                return View();
            }

            HttpContext.Session.SetInt32(Constants.SESSION_USERID, Utils.ToInt(user["UserID"]));
            HttpContext.Session.SetString(Constants.SESSION_USERNAME, Utils.ToStr(user["UserName"]));
            HttpContext.Session.SetString(Constants.SESSION_FULLNAME, Utils.ToStr(user["FullName"]));
            HttpContext.Session.SetString(Constants.SESSION_ROLES, Utils.ToStr(user["Roles"]));
            HttpContext.Session.SetString(Constants.SESSION_DESK, Utils.ToStr(user["Desk"]));
            Logger.Info("Login: " + UserName);

            if (!string.IsNullOrEmpty(ReturnUrl) && Url.IsLocalUrl(ReturnUrl)) return Redirect(ReturnUrl);
            return Redirect("/Home/Index");
        }

        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return Redirect("/Account/Login");
        }
    }
}
