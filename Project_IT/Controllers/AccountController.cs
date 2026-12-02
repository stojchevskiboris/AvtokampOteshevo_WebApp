using Microsoft.AspNet.Identity;
using Microsoft.AspNet.Identity.Owin;
using Microsoft.Owin.Security;
using Project_IT.Models;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Globalization;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using log4net;

namespace Project_IT.Controllers
{
    public class AccountController : Controller
    {
        private static readonly ILog log = LogManager.GetLogger(typeof(AccountController));

        private ApplicationSignInManager _signInManager;
        private ApplicationUserManager _userManager;

        public AccountController()
        {
        }

        public AccountController(ApplicationUserManager userManager, ApplicationSignInManager signInManager)
        {
            UserManager = userManager;
            SignInManager = signInManager;
        }

        public ApplicationSignInManager SignInManager
        {
            get
            {
                return _signInManager ?? HttpContext.GetOwinContext().Get<ApplicationSignInManager>();
            }
            private set
            {
                _signInManager = value;
            }
        }

        public ApplicationUserManager UserManager
        {
            get
            {
                return _userManager ?? HttpContext.GetOwinContext().GetUserManager<ApplicationUserManager>();
            }
            private set
            {
                _userManager = value;
            }
        }

        //
        // GET: /Account/Login
        [AllowAnonymous]
        public ActionResult Login(string returnUrl)
        {
            try
            {
                ViewBag.ReturnUrl = returnUrl;
                return View();
            }
            catch (Exception ex)
            {
                log.Error("Error in Login: " + ex.Message, ex);
                return RedirectToAction("Error", "Home");
            }
        }

        //
        // POST: /Account/Login
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Login(LoginViewModel model, string returnUrl)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return View(model);
                }

                // This doesn't count login failures towards account lockout
                // To enable password failures to trigger account lockout, change to shouldLockout: true
                var result = await SignInManager.PasswordSignInAsync(model.Email, model.Password, model.RememberMe, shouldLockout: false);
                switch (result)
                {
                    case SignInStatus.Success:
                        return RedirectToLocal(returnUrl);
                    case SignInStatus.LockedOut:
                        return View("Lockout");
                    case SignInStatus.RequiresVerification:
                        return RedirectToAction("SendCode", new { ReturnUrl = returnUrl, RememberMe = model.RememberMe });
                    case SignInStatus.Failure:
                    default:
                        ModelState.AddModelError("", "Invalid login attempt.");
                        return View(model);
                }
            }
            catch (Exception ex)
            {
                log.Error("Error in Login [POST]: " + ex.Message, ex);
                return RedirectToAction("Error", "Home");
            }
        }

        //
        // GET: /Account/VerifyCode
        [AllowAnonymous]
        public async Task<ActionResult> VerifyCode(string provider, string returnUrl, bool rememberMe)
        {
            try
            {
                bool isRedirectEnabled = bool.TryParse(ConfigurationManager.AppSettings["AuthenticationRedirect"], out bool enabled) && enabled;
                if (isRedirectEnabled)
                {
                    return RedirectToAction("Index", "Home", new { returnUrl });
                }
                if (!await SignInManager.HasBeenVerifiedAsync())
                {
                    return View("Error");
                }
                return View(new VerifyCodeViewModel { Provider = provider, ReturnUrl = returnUrl, RememberMe = rememberMe });
            }
            catch (Exception ex)
            {
                log.Error("Error in VerifyCode: " + ex.Message, ex);
                return RedirectToAction("Error", "Home");
            }
        }

        //
        // POST: /Account/VerifyCode
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> VerifyCode(VerifyCodeViewModel model)
        {
            try
            {
                bool isRedirectEnabled = bool.TryParse(ConfigurationManager.AppSettings["AuthenticationRedirect"], out bool enabled) && enabled;
                if (isRedirectEnabled)
                {
                    return RedirectToAction("Index", "Home");
                }
                if (!ModelState.IsValid)
                {
                    return View(model);
                }

                // The following code protects for brute force attacks against the two factor codes.
                // If a user enters incorrect codes for a specified amount of time then the user account
                // will be locked out for a specified amount of time.
                // You can configure the account lockout settings in IdentityConfig
                var result = await SignInManager.TwoFactorSignInAsync(model.Provider, model.Code, isPersistent: model.RememberMe, rememberBrowser: model.RememberBrowser);
                switch (result)
                {
                    case SignInStatus.Success:
                        return RedirectToLocal(model.ReturnUrl);
                    case SignInStatus.LockedOut:
                        return View("Lockout");
                    case SignInStatus.Failure:
                    default:
                        ModelState.AddModelError("", "Invalid code.");
                        return View(model);
                }
            }
            catch (Exception ex)
            {
                log.Error("Error in VerifyCode [POST]: " + ex.Message, ex);
                return RedirectToAction("Error", "Home");
            }
        }

        [Authorize(Roles = "Admin")]
        public ActionResult AddUserToRole()
        {
            try
            {
                bool isRedirectEnabled = bool.TryParse(ConfigurationManager.AppSettings["AuthenticationRedirect"], out bool enabled) && enabled;
                if (isRedirectEnabled)
                {
                    return RedirectToAction("Index", "Home");
                }
                AddToRoleModel model = new AddToRoleModel();
                model.Roles = new List<string>() { "Admin" };
                return View(model);
            }
            catch (Exception ex)
            {
                log.Error("Error in AddUserToRole: " + ex.Message, ex);
                return RedirectToAction("Error", "Home");
            }
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult AddUserToRole(AddToRoleModel model)
        {
            try
            {
                bool isRedirectEnabled = bool.TryParse(ConfigurationManager.AppSettings["AuthenticationRedirect"], out bool enabled) && enabled;
                if (isRedirectEnabled)
                {
                    return RedirectToAction("Index", "Home");
                }
                if (ModelState.IsValid)
                {
                    var allowedRoles = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Admin" };
                    if (string.IsNullOrWhiteSpace(model.SelectedRole) || !allowedRoles.Contains(model.SelectedRole))
                    {
                        return RedirectToAction("AddUserToRole", "Account");
                    }

                    var email = model.Email;
                    var user = UserManager.FindByEmail(email);
                    if (user == null)
                    {
                        return RedirectToAction("AddUserToRole", "Account");
                    }
                    UserManager.AddToRole(user.Id, model.SelectedRole);
                    return RedirectToAction("Index", "Home");
                }
                return RedirectToAction("AddUserToRole", "Account");
            }
            catch (Exception ex)
            {
                log.Error("Error in AddUserToRole [POST]: " + ex.Message, ex);
                return RedirectToAction("Error", "Home");
            }
        }

        //
        // GET: /Account/Register
        [AllowAnonymous]
        public ActionResult Register()
        {
            try
            {
                bool isRedirectEnabled = bool.TryParse(ConfigurationManager.AppSettings["AuthenticationRedirect"], out bool enabled) && enabled;
                if (isRedirectEnabled)
                {
                    return RedirectToAction("Index", "Home");
                }
                return View();
            }
            catch (Exception ex)
            {
                log.Error("Error in Register: " + ex.Message, ex);
                return RedirectToAction("Error", "Home");
            }
        }

        //
        // POST: /Account/Register
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Register(RegisterViewModel model)
        {
            try
            {
                bool isRedirectEnabled = bool.TryParse(ConfigurationManager.AppSettings["AuthenticationRedirect"], out bool enabled) && enabled;
                if (isRedirectEnabled)
                {
                    return RedirectToAction("Index", "Home");
                }

                // Prevent registration if at least one user already exists in the database
                if (UserManager.Users.Any())
                {
                    ModelState.AddModelError("", "Registration is disabled because a user account already exists.");
                    //return View(model);

                    return RedirectToAction("Index", "Home");
                }

                if (ModelState.IsValid)
                {
                    var user = new ApplicationUser { UserName = model.Email, Email = model.Email };
                    var result = await UserManager.CreateAsync(user, model.Password);
                    if (result.Succeeded)
                    {
                        await SignInManager.SignInAsync(user, isPersistent: false, rememberBrowser: false);

                        // For more information on how to enable account confirmation and password reset please visit https://go.microsoft.com/fwlink/?LinkID=320771
                        // Send an email with this link
                        // string code = await UserManager.GenerateEmailConfirmationTokenAsync(user.Id);
                        // var callbackUrl = Url.Action("ConfirmEmail", "Account", new { userId = user.Id, code = code }, protocol: Request.Url.Scheme);
                        // await UserManager.SendEmailAsync(user.Id, "Confirm your account", "Please confirm your account by clicking <a href=\"" + callbackUrl + "\">here</a>");

                        return RedirectToAction("Index", "Home");
                    }
                    AddErrors(result);
                }

                return View(model);
            }
            catch (Exception ex)
            {
                log.Error("Error in Register [POST]: " + ex.Message, ex);
                return RedirectToAction("Error", "Home");
            }
        }

        //
        // GET: /Account/ConfirmEmail
        [AllowAnonymous]
        public async Task<ActionResult> ConfirmEmail(string userId, string code)
        {
            try
            {
                bool isRedirectEnabled = bool.TryParse(ConfigurationManager.AppSettings["AuthenticationRedirect"], out bool enabled) && enabled;
                if (isRedirectEnabled)
                {
                    return RedirectToAction("Index", "Home");
                }
                if (userId == null || code == null)
                {
                    return View("Error");
                }
                var result = await UserManager.ConfirmEmailAsync(userId, code);
                return View(result.Succeeded ? "ConfirmEmail" : "Error");
            }
            catch (Exception ex)
            {
                log.Error("Error in ConfirmEmail: " + ex.Message, ex);
                return RedirectToAction("Error", "Home");
            }
        }

        //
        // GET: /Account/ForgotPassword
        [AllowAnonymous]
        public ActionResult ForgotPassword()
        {
            try
            {
                bool isRedirectEnabled = bool.TryParse(ConfigurationManager.AppSettings["AuthenticationRedirect"], out bool enabled) && enabled;
                if (isRedirectEnabled)
                {
                    return RedirectToAction("Index", "Home");
                }
                return View();
            }
            catch (Exception ex)
            {
                log.Error("Error in ForgotPassword: " + ex.Message, ex);
                return RedirectToAction("Error", "Home");
            }
        }

        //
        // POST: /Account/ForgotPassword
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> ForgotPassword(ForgotPasswordViewModel model)
        {
            try
            {
                bool isRedirectEnabled = bool.TryParse(ConfigurationManager.AppSettings["AuthenticationRedirect"], out bool enabled) && enabled;
                if (isRedirectEnabled)
                {
                    return RedirectToAction("Index", "Home");
                }
                if (ModelState.IsValid)
                {
                    var user = await UserManager.FindByNameAsync(model.Email);
                    if (user == null || !(await UserManager.IsEmailConfirmedAsync(user.Id)))
                    {
                        return View("ForgotPasswordConfirmation");
                    }

                    // For more information on how to enable account confirmation and password reset please visit https://go.microsoft.com/fwlink/?LinkID=320771
                    // Send an email with this link
                    // string code = await UserManager.GeneratePasswordResetTokenAsync(user.Id);
                    // var callbackUrl = Url.Action("ResetPassword", "Account", new { userId = user.Id, code = code }, protocol: Request.Url.Scheme);
                    // await UserManager.SendEmailAsync(user.Id, "Reset Password", "Please reset your password by clicking <a href=\"" + callbackUrl + "\">here</a>");
                    // return RedirectToAction("ForgotPasswordConfirmation", "Account");
                }

                return View(model);
            }
            catch (Exception ex)
            {
                log.Error("Error in ForgotPassword [POST]: " + ex.Message, ex);
                return RedirectToAction("Error", "Home");
            }
        }

        //
        // GET: /Account/ForgotPasswordConfirmation
        [AllowAnonymous]
        public ActionResult ForgotPasswordConfirmation()
        {
            try
            {
                bool isRedirectEnabled = bool.TryParse(ConfigurationManager.AppSettings["AuthenticationRedirect"], out bool enabled) && enabled;
                if (isRedirectEnabled)
                {
                    return RedirectToAction("Index", "Home");
                }
                return View();
            }
            catch (Exception ex)
            {
                log.Error("Error in ForgotPasswordConfirmation: " + ex.Message, ex);
                return RedirectToAction("Error", "Home");
            }
        }

        //
        // GET: /Account/ResetPassword
        [AllowAnonymous]
        public ActionResult ResetPassword(string code)
        {
            try
            {
                bool isRedirectEnabled = bool.TryParse(ConfigurationManager.AppSettings["AuthenticationRedirect"], out bool enabled) && enabled;
                if (isRedirectEnabled)
                {
                    return RedirectToAction("Index", "Home");
                }
                return code == null ? View("Error") : View();
            }
            catch (Exception ex)
            {
                log.Error("Error in ResetPassword: " + ex.Message, ex);
                return RedirectToAction("Error", "Home");
            }
        }

        //
        // POST: /Account/ResetPassword
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> ResetPassword(ResetPasswordViewModel model)
        {
            try
            {
                bool isRedirectEnabled = bool.TryParse(ConfigurationManager.AppSettings["AuthenticationRedirect"], out bool enabled) && enabled;
                if (isRedirectEnabled)
                {
                    return RedirectToAction("Index", "Home");
                }
                if (!ModelState.IsValid)
                {
                    return View(model);
                }
                var user = await UserManager.FindByNameAsync(model.Email);
                if (user == null)
                {
                    return RedirectToAction("ResetPasswordConfirmation", "Account");
                }
                var result = await UserManager.ResetPasswordAsync(user.Id, model.Code, model.Password);
                if (result.Succeeded)
                {
                    return RedirectToAction("ResetPasswordConfirmation", "Account");
                }
                AddErrors(result);
                return View();
            }
            catch (Exception ex)
            {
                log.Error("Error in ResetPassword [POST]: " + ex.Message, ex);
                return RedirectToAction("Error", "Home");
            }
        }

        //
        // GET: /Account/ResetPasswordConfirmation
        [AllowAnonymous]
        public ActionResult ResetPasswordConfirmation()
        {
            try
            {
                bool isRedirectEnabled = bool.TryParse(ConfigurationManager.AppSettings["AuthenticationRedirect"], out bool enabled) && enabled;
                if (isRedirectEnabled)
                {
                    return RedirectToAction("Index", "Home");
                }
                return View();
            }
            catch (Exception ex)
            {
                log.Error("Error in ResetPasswordConfirmation: " + ex.Message, ex);
                return RedirectToAction("Error", "Home");
            }
        }

        //
        // POST: /Account/ExternalLogin
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public ActionResult ExternalLogin(string provider, string returnUrl)
        {
            try
            {
                bool isRedirectEnabled = bool.TryParse(ConfigurationManager.AppSettings["AuthenticationRedirect"], out bool enabled) && enabled;
                if (isRedirectEnabled)
                {
                    return RedirectToAction("Index", "Home");
                }
                return new ChallengeResult(provider, Url.Action("ExternalLoginCallback", "Account", new { ReturnUrl = returnUrl }));
            }
            catch (Exception ex)
            {
                log.Error("Error in ExternalLogin: " + ex.Message, ex);
                return RedirectToAction("Error", "Home");
            }
        }

        //
        // GET: /Account/SendCode
        [AllowAnonymous]
        public async Task<ActionResult> SendCode(string returnUrl, bool rememberMe)
        {
            try
            {
                bool isRedirectEnabled = bool.TryParse(ConfigurationManager.AppSettings["AuthenticationRedirect"], out bool enabled) && enabled;
                if (isRedirectEnabled)
                {
                    return RedirectToAction("Index", "Home");
                }
                var userId = await SignInManager.GetVerifiedUserIdAsync();
                if (userId == null)
                {
                    return View("Error");
                }
                var userFactors = await UserManager.GetValidTwoFactorProvidersAsync(userId);
                var factorOptions = userFactors.Select(purpose => new SelectListItem { Text = purpose, Value = purpose }).ToList();
                return View(new SendCodeViewModel { Providers = factorOptions, ReturnUrl = returnUrl, RememberMe = rememberMe });
            }
            catch (Exception ex)
            {
                log.Error("Error in SendCode: " + ex.Message, ex);
                return RedirectToAction("Error", "Home");
            }
        }

        //
        // POST: /Account/SendCode
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> SendCode(SendCodeViewModel model)
        {
            try
            {
                bool isRedirectEnabled = bool.TryParse(ConfigurationManager.AppSettings["AuthenticationRedirect"], out bool enabled) && enabled;
                if (isRedirectEnabled)
                {
                    return RedirectToAction("Index", "Home");
                }
                if (!ModelState.IsValid)
                {
                    return View();
                }

                if (!await SignInManager.SendTwoFactorCodeAsync(model.SelectedProvider))
                {
                    return View("Error");
                }
                return RedirectToAction("VerifyCode", new { Provider = model.SelectedProvider, ReturnUrl = model.ReturnUrl, RememberMe = model.RememberMe });
            }
            catch (Exception ex)
            {
                log.Error("Error in SendCode [POST]: " + ex.Message, ex);
                return RedirectToAction("Error", "Home");
            }
        }

        //
        // GET: /Account/ExternalLoginCallback
        [AllowAnonymous]
        public async Task<ActionResult> ExternalLoginCallback(string returnUrl)
        {
            try
            {
                bool isRedirectEnabled = bool.TryParse(ConfigurationManager.AppSettings["AuthenticationRedirect"], out bool enabled) && enabled;
                if (isRedirectEnabled)
                {
                    return RedirectToAction("Index", "Home");
                }
                var loginInfo = await AuthenticationManager.GetExternalLoginInfoAsync();
                if (loginInfo == null)
                {
                    return RedirectToAction("Login");
                }

                var result = await SignInManager.ExternalSignInAsync(loginInfo, isPersistent: false);
                switch (result)
                {
                    case SignInStatus.Success:
                        return RedirectToLocal(returnUrl);
                    case SignInStatus.LockedOut:
                        return View("Lockout");
                    case SignInStatus.RequiresVerification:
                        return RedirectToAction("SendCode", new { ReturnUrl = returnUrl, RememberMe = false });
                    case SignInStatus.Failure:
                    default:
                        ViewBag.ReturnUrl = returnUrl;
                        ViewBag.LoginProvider = loginInfo.Login.LoginProvider;
                        return View("ExternalLoginConfirmation", new ExternalLoginConfirmationViewModel { Email = loginInfo.Email });
                }
            }
            catch (Exception ex)
            {
                log.Error("Error in ExternalLoginCallback: " + ex.Message, ex);
                return RedirectToAction("Error", "Home");
            }
        }

        //
        // POST: /Account/ExternalLoginConfirmation
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> ExternalLoginConfirmation(ExternalLoginConfirmationViewModel model, string returnUrl)
        {
            try
            {
                bool isRedirectEnabled = bool.TryParse(ConfigurationManager.AppSettings["AuthenticationRedirect"], out bool enabled) && enabled;
                if (isRedirectEnabled)
                {
                    return RedirectToAction("Index", "Home");
                }
                if (User.Identity.IsAuthenticated)
                {
                    return RedirectToAction("Index", "Manage");
                }

                if (ModelState.IsValid)
                {
                    var info = await AuthenticationManager.GetExternalLoginInfoAsync();
                    if (info == null)
                    {
                        return View("ExternalLoginFailure");
                    }
                    var user = new ApplicationUser { UserName = model.Email, Email = model.Email };
                    var result = await UserManager.CreateAsync(user);
                    if (result.Succeeded)
                    {
                        result = await UserManager.AddLoginAsync(user.Id, info.Login);
                        if (result.Succeeded)
                        {
                            await SignInManager.SignInAsync(user, isPersistent: false, rememberBrowser: false);
                            return RedirectToLocal(returnUrl);
                        }
                    }
                    AddErrors(result);
                }

                ViewBag.ReturnUrl = returnUrl;
                return View(model);
            }
            catch (Exception ex)
            {
                log.Error("Error in ExternalLoginConfirmation: " + ex.Message, ex);
                return RedirectToAction("Error", "Home");
            }
        }

        //
        // POST: /Account/LogOff
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult LogOff()
        {
            try
            {
                AuthenticationManager.SignOut(DefaultAuthenticationTypes.ApplicationCookie);
                return RedirectToAction("Index", "Home");
            }
            catch (Exception ex)
            {
                log.Error("Error in LogOff: " + ex.Message, ex);
                return RedirectToAction("Error", "Home");
            }
        }

        //
        // GET: /Account/ExternalLoginFailure
        [AllowAnonymous]
        public ActionResult ExternalLoginFailure()
        {
            try
            {
                return View();
            }
            catch (Exception ex)
            {
                log.Error("Error in ExternalLoginFailure: " + ex.Message, ex);
                return RedirectToAction("Error", "Home");
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_userManager != null)
                {
                    _userManager.Dispose();
                    _userManager = null;
                }

                if (_signInManager != null)
                {
                    _signInManager.Dispose();
                    _signInManager = null;
                }
            }

            base.Dispose(disposing);
        }

        #region Helpers
        private const string XsrfKey = "XsrfId";

        private IAuthenticationManager AuthenticationManager
        {
            get
            {
                return HttpContext.GetOwinContext().Authentication;
            }
        }

        private void AddErrors(IdentityResult result)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError("", error);
            }
        }

        private ActionResult RedirectToLocal(string returnUrl)
        {
            if (Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }
            return RedirectToAction("Index", "Home");
        }

        internal class ChallengeResult : HttpUnauthorizedResult
        {
            public ChallengeResult(string provider, string redirectUri)
                : this(provider, redirectUri, null)
            {
            }

            public ChallengeResult(string provider, string redirectUri, string userId)
            {
                LoginProvider = provider;
                RedirectUri = redirectUri;
                UserId = userId;
            }

            public string LoginProvider { get; set; }
            public string RedirectUri { get; set; }
            public string UserId { get; set; }

            public override void ExecuteResult(ControllerContext context)
            {
                var properties = new AuthenticationProperties { RedirectUri = RedirectUri };
                if (UserId != null)
                {
                    properties.Dictionary[XsrfKey] = UserId;
                }
                context.HttpContext.GetOwinContext().Authentication.Challenge(properties, LoginProvider);
            }
        }
        #endregion
    }
}
