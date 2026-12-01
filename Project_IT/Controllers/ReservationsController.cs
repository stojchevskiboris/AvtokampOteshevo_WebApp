using System;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using System.Web;
using System.Web.Caching;
using System.Web.Mvc;
using log4net;
using Project_IT.Filters;
using Project_IT.Helpers;
using Project_IT.Models;
using Project_IT.Models.ViewModels;
using Project_IT.Services.Interfaces;

namespace Project_IT.Controllers
{
    public class ReservationsController : Controller
    {
        private static readonly ILog log = LogManager.GetLogger(typeof(ReservationsController));
        private readonly IReservationService _reservationService;
        private readonly ISettingService _settingService;

        public ReservationsController(IReservationService reservationService, ISettingService settingService)
        {
            _reservationService = reservationService;
            _settingService = settingService;
        }

        public async Task<ActionResult> New()
        {
            try
            {
                var prices = await _settingService.GetSettingAsync("BookingPrices", new BookingPricesViewModel
                {
                    PricePerNightBungalow1 = 10.00m,
                    LabelBungalow1 = new TItleModel { Name = "Бунгалов 1", NameEn = "Bungalow 1" },
                    PricePerNightBungalow2 = 12.00m,
                    LabelBungalow2 = new TItleModel { Name = "Бунгалов 2", NameEn = "Bungalow 2" },
                    PricePerNightBungalow3 = 15.00m,
                    LabelBungalow3 = new TItleModel { Name = "Бунгалов 3", NameEn = "Bungalow 3" },
                    PricePerNightTrailer = 8.00m,
                    LabelTrailer = new TItleModel { Name = "Приколка", NameEn = "Trailer" },
                    PitchFee = 5.00m,
                    LabelPitch = new TItleModel { Name = "Такса за плац", NameEn = "Pitch Fee" }
                });

                ViewBag.Prices = prices;
                return View();
            }
            catch (Exception ex)
            {
                log.Error("Error in New: " + ex.Message, ex);
                return RedirectToAction("Error", "Home");
            }
        }

        private const int MaxReservationsPerWindow = 5;
        private static readonly TimeSpan RateLimitWindow = TimeSpan.FromMinutes(10);
        private static readonly object RateLimitLock = new object();

        [HttpPost]
        [ValidateHeaderAntiForgeryToken]
        public async Task<ActionResult> Save(ReservationSubmissionModel model)
        {
            try
            {
                if (model == null)
                {
                    return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
                }

                var userAgent = Request?.UserAgent;
                var userHostAddress = GetRequestIpAddress();

                if (IsRateLimited(userHostAddress))
                {
                    Response.StatusCode = 429;
                    return Json(new { status = "error", message = "Too many requests. Please try again later." });
                }

                var currentCulture = CultureHelper.Detect(Request);

                var result = await _reservationService.ProcessReservationSubmissionAsync(
                    model, userAgent, userHostAddress, currentCulture);

                if (result.Success)
                {
                    return Json(new { status = "success" });
                }

                if (result.ValidationErrors != null)
                {
                    return Json(new { status = "error", errors = result.ValidationErrors });
                }

                return Json(new { status = "error", message = result.ErrorMessage ?? "Unable to save reservation." });
            }
            catch (Exception ex)
            {
                log.Error("Error in Save: " + ex.Message, ex);
                return RedirectToAction("Error", "Home");
            }
        }

        private static bool IsRateLimited(string ipAddress)
        {
            var key = "res_rl_" + (string.IsNullOrWhiteSpace(ipAddress) ? "unknown" : ipAddress.Trim());
            lock (RateLimitLock)
            {
                int currentCount = HttpRuntime.Cache[key] is int count ? count : 0;
                if (currentCount >= MaxReservationsPerWindow)
                {
                    return true;
                }

                HttpRuntime.Cache.Insert(
                    key,
                    currentCount + 1,
                    null,
                    DateTime.UtcNow.Add(RateLimitWindow),
                    Cache.NoSlidingExpiration,
                    CacheItemPriority.Normal,
                    null);

                return false;
            }
        }

        private string GetRequestIpAddress()
        {
            var forwarded = Request?.ServerVariables["HTTP_X_FORWARDED_FOR"];
            if (!string.IsNullOrWhiteSpace(forwarded))
            {
                var firstIp = forwarded.Split(',').FirstOrDefault();
                if (!string.IsNullOrWhiteSpace(firstIp))
                {
                    return firstIp.Trim();
                }
            }

            return Request?.UserHostAddress;
        }
    }
}
