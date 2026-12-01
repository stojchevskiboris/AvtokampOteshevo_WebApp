using log4net;
using Project_IT.Helpers;
using Project_IT.Models;
using Project_IT.Services.Interfaces;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;

namespace Project_IT.Services.Implementations
{
    public class ReservationService : IReservationService
    {
        private static readonly ILog log = LogManager.GetLogger(typeof(ReservationService));
        private readonly ApplicationDbContext _db;
        private readonly ISmtpService _smtpService;

        public ReservationService(ApplicationDbContext db, ISmtpService smtpService)
        {
            _db = db;
            _smtpService = smtpService;
        }

        public IEnumerable<Reservation> GetAllReservations()
        {
            try
            {
                var reservations = _db.Reservations;
                if (reservations != null && reservations.Any())
                {
                    return reservations.OrderByDescending(r => r.CreatedOn).ToList();
                }
                return new List<Reservation>();
            }
            catch (Exception ex)
            {
                log.Error("Error fetching all reservations: " + ex.Message, ex);
                throw;
            }
        }

        public Reservation GetReservationById(int id)
        {
            try
            {
                return _db.Reservations.Find(id);
            }
            catch (Exception ex)
            {
                log.Error($"Error fetching reservation with ID {id}: " + ex.Message, ex);
                throw;
            }
        }

        public void CreateReservation(Reservation reservation)
        {
            try
            {
                if (reservation.CreatedOn == default(DateTime))
                {
                    reservation.CreatedOn = DateTime.UtcNow;
                }
                _db.Reservations.Add(reservation);
                _db.SaveChanges();
            }
            catch (Exception ex)
            {
                log.Error("Error creating reservation: " + ex.Message, ex);
                throw;
            }
        }

        public void UpdateReservation(Reservation reservation)
        {
            try
            {
                var existing = _db.Reservations.Find(reservation.Id);
                if (existing == null)
                {
                    throw new KeyNotFoundException($"Reservation with ID {reservation.Id} was not found.");
                }

                existing.FullName = reservation.FullName;
                existing.Email = reservation.Email;
                existing.Phone = reservation.Phone;
                existing.AccommodationType = reservation.AccommodationType;
                existing.CheckInDate = reservation.CheckInDate;
                existing.CheckOutDate = reservation.CheckOutDate;
                existing.Guests = reservation.Guests;
                existing.Days = reservation.Days;
                existing.Status = reservation.Status;
                existing.Info = reservation.Info;
                existing.Price = reservation.Price;
                existing.ModifiedOn = DateTime.UtcNow;

                if (!string.IsNullOrWhiteSpace(existing.FullName))
                {
                    var parts = existing.FullName.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                    existing.FirstName = parts.Length > 0 ? parts[0] : existing.FullName;
                    existing.LastName = parts.Length > 1 ? string.Join(" ", parts.Skip(1)) : string.Empty;
                }

                _db.SaveChanges();
            }
            catch (Exception ex)
            {
                log.Error($"Error updating reservation with ID {reservation?.Id}: " + ex.Message, ex);
                throw;
            }
        }

        public void DeleteReservation(int id)
        {
            try
            {
                var reservation = _db.Reservations.Find(id);
                if (reservation != null)
                {
                    _db.Reservations.Remove(reservation);
                    _db.SaveChanges();
                }
            }
            catch (Exception ex)
            {
                log.Error($"Error deleting reservation with ID {id}: " + ex.Message, ex);
                throw;
            }
        }

        public async Task<ReservationSubmissionResult> ProcessReservationSubmissionAsync(
            ReservationSubmissionModel model, string userAgent, string userHostAddress, string culture = null)
        {
            var result = new ReservationSubmissionResult();

            try
            {
                if (model == null)
                {
                    result.ErrorMessage = "Invalid submission model.";
                    return result;
                }

                var email = (model.Email ?? string.Empty).Trim();
                var fullName = (model.FullName ?? string.Empty).Trim();
                var phone = (model.Phone ?? string.Empty).Trim();

                if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(phone))
                {
                    result.ErrorMessage = "Missing required fields.";
                    return result;
                }

                var checkIn = string.IsNullOrEmpty(model.CheckInDate) ? null : ParseDate(model.CheckInDate);
                var checkOut = string.IsNullOrEmpty(model.CheckOutDate) ? null : ParseDate(model.CheckOutDate);
                var guests = ParseInt(model.Guests);

                var nameParts = fullName.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                var firstName = nameParts.Length > 0 ? nameParts[0] : fullName;
                var lastName = nameParts.Length > 1 ? string.Join(" ", nameParts.Skip(1)) : string.Empty;

                var ipAddress = !string.IsNullOrWhiteSpace(userHostAddress) ? userHostAddress : null;

                var reservation = new Reservation
                {
                    FullName = fullName,
                    FirstName = firstName,
                    LastName = lastName,
                    Email = email,
                    Phone = phone,
                    Guests = guests < 0 ? 0 : guests,
                    AccommodationType = model.AccommodationType,
                    CheckInDate = checkIn,
                    CheckOutDate = checkOut,
                    Days = checkIn.HasValue && checkOut.HasValue ? CalculateDays(checkIn.Value, checkOut.Value) : 0,
                    Info = model.Info,
                    Status = "New",
                    CreatedOn = DateTime.UtcNow,
                    ModifiedOn = null,
                    UserOs = model.UserOs,
                    UserPlatform = model.UserPlatform,
                    UserAgent = string.IsNullOrWhiteSpace(model.UserAgent) ? userAgent : model.UserAgent,
                    IPAddress = ipAddress,
                    UserIp = string.IsNullOrWhiteSpace(model.UserIp) ? ipAddress : model.UserIp,
                    UserBrowser = model.UserBrowser,
                    UserVersion = model.UserVersion,
                    UserCountry = model.UserCountry,
                    UserReferrer = model.UserReferrer,
                    Price = 0
                };

                var validationContext = new ValidationContext(reservation, serviceProvider: null, items: null);
                var results = new List<ValidationResult>();

                if (!Validator.TryValidateObject(reservation, validationContext, results, validateAllProperties: true))
                {
                    result.ValidationErrors = results
                        .GroupBy(r => r.MemberNames.FirstOrDefault() ?? string.Empty)
                        .ToDictionary(g => g.Key, g => g.Select(r => r.ErrorMessage));
                    result.ErrorMessage = "Validation failed.";
                    return result;
                }

                _db.Reservations.Add(reservation);
                _db.SaveChanges();

                var activeCulture = !string.IsNullOrWhiteSpace(culture) ? culture : CultureHelper.Current;

                await SendAdminNotificationEmailAsync(reservation);
                await SendClientConfirmationEmailAsync(reservation, activeCulture);

                result.Success = true;
                return result;
            }
            catch (Exception ex)
            {
                log.Error("Error processing reservation submission: " + ex.Message, ex);
                throw;
            }
        }

        private async Task<bool> SendAdminNotificationEmailAsync(Reservation reservation)
        {
            try
            {
                string adminEmail = "avtokamp.otesevo@gmail.com";
                string templateContent = LoadTemplate("adminTemplate.html");

                if (string.IsNullOrWhiteSpace(templateContent))
                {
                    log.Warn("Admin email template (adminTemplate.html) is empty or could not be loaded.");
                    return false;
                }

                string safeReferrerUrl = SanitizeHttpUrl(reservation.UserReferrer);
                string htmlContent = templateContent
                    .Replace("{{customer_name}}", EncodeHtml(reservation.FullName))
                    .Replace("{{customer_email}}", EncodeHtml(reservation.Email))
                    .Replace("{{smestuvanje}}", EncodeHtml(reservation.AccommodationType))
                    .Replace("{{guests}}", reservation.Guests.ToString())
                    .Replace("{{check_in}}", reservation.CheckInDate.HasValue ? reservation.CheckInDate.Value.ToString("dd.MM.yyyy") : "/")
                    .Replace("{{check_out}}", reservation.CheckOutDate.HasValue ? reservation.CheckOutDate.Value.ToString("dd.MM.yyyy") : "/")
                    .Replace("{{phone}}", EncodeHtml(reservation.Phone))
                    .Replace("{{message}}", EncodeHtml(reservation.Info))
                    .Replace("{{user_os}}", EncodeHtml(reservation.UserOs))
                    .Replace("{{user_platform}}", EncodeHtml(reservation.UserPlatform))
                    .Replace("{{user_browser}}", EncodeHtml(reservation.UserBrowser))
                    .Replace("{{user_referrer}}", EncodeHtml(safeReferrerUrl));

                string safeName = SanitizeHeaderValue(reservation.FullName);
                string subject = "Ново барање за резервација - " + safeName;

                return await _smtpService.SendEmailAsync(adminEmail, subject, htmlContent, replyToEmail: reservation.Email);
            }
            catch (Exception ex)
            {
                log.Error("Error in SendAdminNotificationEmailAsync: " + ex.Message, ex);
                return false;
            }
        }

        private async Task<bool> SendClientConfirmationEmailAsync(Reservation reservation, string culture)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(reservation.Email))
                {
                    log.Warn("Client email is empty; skipping client confirmation email.");
                    return false;
                }

                string langCode = CultureHelper.IsSupported(culture) ? culture.ToLowerInvariant() : CultureHelper.Default;
                CultureInfo ci = CultureInfo.GetCultureInfo(langCode == "mk" ? "mk-MK" : (langCode == "en" ? "en-GB" : langCode));

                string templateContent = LoadTemplate("clientTemplate.html");

                if (string.IsNullOrWhiteSpace(templateContent))
                {
                    log.Warn("Client email template (clientTemplate.html) is empty or could not be loaded.");
                    return false;
                }

                string title = GetLocalizedString("Email_Client_Title", ci);
                string header = GetLocalizedString("Email_Client_Header", ci);
                string banner = GetLocalizedString("Email_Client_Banner", ci);
                string greeting = GetLocalizedString("Email_Client_Greeting", ci);
                string intro = GetLocalizedString("Email_Client_Intro", ci);
                string summaryTitle = GetLocalizedString("Email_Client_Summary_Title", ci);
                string labelAcc = GetLocalizedString("Res_Accommodation", ci);
                string labelGuests = GetLocalizedString("Res_Guests", ci);
                string labelCheckIn = GetLocalizedString("Res_CheckIn", ci);
                string labelCheckOut = GetLocalizedString("Res_CheckOut", ci);
                string labelPhone = GetLocalizedString("Res_Phone", ci);
                string labelNote = GetLocalizedString("Res_Info", ci);
                string nextStepsTitle = GetLocalizedString("Email_Client_NextSteps_Title", ci);
                string nextStepsText = GetLocalizedString("Email_Client_NextSteps_Text", ci);
                string notice = GetLocalizedString("Email_Client_Notice", ci);
                string siteName = GetLocalizedString("Site_Name", ci);
                string siteLocation = GetLocalizedString("Site_Footer_Location", ci);
                string accommodation = GetLocalizedString(reservation.AccommodationType, ci);

                string htmlContent = templateContent
                    .Replace("{{lang_code}}", EncodeHtml(langCode))
                    .Replace("{{email_client_title}}", EncodeHtml(title))
                    .Replace("{{site_name}}", EncodeHtml(siteName))
                    .Replace("{{email_client_header}}", EncodeHtml(header))
                    .Replace("{{email_client_banner}}", EncodeHtml(banner))
                    .Replace("{{email_client_greeting}}", EncodeHtml(greeting))
                    .Replace("{{customer_name}}", EncodeHtml(reservation.FullName))
                    .Replace("{{email_client_intro}}", EncodeHtml(intro))
                    .Replace("{{email_client_summary_title}}", EncodeHtml(summaryTitle))
                    .Replace("{{label_accommodation}}", EncodeHtml(labelAcc))
                    .Replace("{{smestuvanje}}", EncodeHtml(accommodation))
                    .Replace("{{label_guests}}", EncodeHtml(labelGuests))
                    .Replace("{{guests}}", reservation.Guests.ToString())
                    .Replace("{{label_check_in}}", EncodeHtml(labelCheckIn))
                    .Replace("{{check_in}}", reservation.CheckInDate.HasValue ? reservation.CheckInDate.Value.ToString("dd.MM.yyyy") : "/")
                    .Replace("{{label_check_out}}", EncodeHtml(labelCheckOut))
                    .Replace("{{check_out}}", reservation.CheckOutDate.HasValue ? reservation.CheckOutDate.Value.ToString("dd.MM.yyyy") : "/")
                    .Replace("{{label_phone}}", EncodeHtml(labelPhone))
                    .Replace("{{phone}}", EncodeHtml(reservation.Phone))
                    .Replace("{{label_note}}", EncodeHtml(labelNote))
                    .Replace("{{note}}", EncodeHtml(reservation.Info))
                    .Replace("{{email_client_next_steps_title}}", EncodeHtml(nextStepsTitle))
                    .Replace("{{email_client_next_steps_text}}", EncodeHtml(nextStepsText))
                    .Replace("{{email_client_notice}}", EncodeHtml(notice))
                    .Replace("{{site_location}}", EncodeHtml(siteLocation));

                string subject = !string.IsNullOrWhiteSpace(title) ? title : "Потврда за примено барање - Автокамп Отешево";

                return await _smtpService.SendEmailAsync(reservation.Email, subject, htmlContent);
            }
            catch (Exception ex)
            {
                log.Error($"Error in SendClientConfirmationEmailAsync for culture {culture}: " + ex.Message, ex);
                return false;
            }
        }

        private static string LoadTemplate(string templateName)
        {
            try
            {
                string basePath = AppDomain.CurrentDomain.BaseDirectory;
                string path = Path.Combine(basePath, "Templates", templateName);
                if (File.Exists(path))
                {
                    return File.ReadAllText(path, Encoding.UTF8);
                }
            }
            catch (Exception ex)
            {
                log.Error($"Error loading template {templateName}: " + ex.Message, ex);
            }
            return string.Empty;
        }

        private static string GetLocalizedString(string key, CultureInfo ci)
        {
            try
            {
                string str = Otesevo.Resources.Strings.ResourceManager.GetString(key, ci);
                if (!string.IsNullOrEmpty(str))
                {
                    return str;
                }
            }
            catch { }

            try
            {
                return Otesevo.Resources.Strings.ResourceManager.GetString(key, CultureInfo.InvariantCulture)
                    ?? Otesevo.Resources.Strings.ResourceManager.GetString(key)
                    ?? string.Empty;
            }
            catch
            {
                return string.Empty;
            }
        }

        private static DateTime? ParseDate(string value)
        {
            if (string.IsNullOrWhiteSpace(value) || string.Equals(value, "Null", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            if (DateTime.TryParseExact(value, "dd.MM.yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
            {
                return parsed;
            }

            if (DateTime.TryParse(value, out parsed))
            {
                return parsed;
            }

            return null;
        }

        private static int ParseInt(string value)
        {
            return int.TryParse(value, out var parsed) ? parsed : 0;
        }

        private static string EncodeHtml(string value)
        {
            return WebUtility.HtmlEncode(value ?? string.Empty);
        }

        private static string SanitizeHeaderValue(string value)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;
            return value.Replace("\r", string.Empty).Replace("\n", string.Empty).Trim();
        }

        private static string SanitizeHttpUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return string.Empty;
            if (Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri) &&
                (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
            {
                return uri.AbsoluteUri;
            }
            return string.Empty;
        }

        private static int CalculateDays(DateTime checkIn, DateTime checkOut)
        {
            var days = (checkOut.Date - checkIn.Date).Days;
            return days > 0 ? days : 0;
        }
    }
}
