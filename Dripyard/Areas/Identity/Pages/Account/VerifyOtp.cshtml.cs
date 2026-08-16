using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Logging;
using System;

namespace Dripyard.Areas.Identity.Pages.Account
{
    public class VerifyOtpModel : PageModel
    {
        private readonly ILogger<VerifyOtpModel> _logger;

        public VerifyOtpModel(ILogger<VerifyOtpModel> logger)
        {
            _logger = logger;
        }

        [BindProperty]
        public string Otp { get; set; } // The OTP entered by the user

        public IActionResult OnGet()
        {
            // This method is triggered when the page is first loaded (GET request)
            return Page();
        }

        public IActionResult OnPost()
        {
            // Retrieve the stored OTP and expiration time from the session
            string storedOtp = HttpContext.Session.GetString("Otp");
            string storedOtpExpiration = HttpContext.Session.GetString("OtpExpiration");

            // If OTP or expiration time is not found, the OTP session might be invalid or expired
            if (storedOtp == null || storedOtpExpiration == null)
            {
                ModelState.AddModelError(string.Empty, "OTP is invalid or expired.");
                return Page();
            }

            // Convert the stored expiration time to DateTime
            DateTime otpExpiration;
            if (!DateTime.TryParse(storedOtpExpiration, out otpExpiration))
            {
                ModelState.AddModelError(string.Empty, "OTP expiration time is invalid.");
                return Page();
            }

            // Check if the OTP has expired
            if (DateTime.UtcNow > otpExpiration)
            {
                ModelState.AddModelError(string.Empty, "OTP has expired.");
                return Page();
            }

            // If the OTP entered by the user matches the stored OTP
            if (Otp == storedOtp)
            {
                // OTP verified successfully, log the user in or perform further actions
                _logger.LogInformation("OTP verified successfully.");

                // Optionally, you can sign the user in here if needed
                // Example: await _signInManager.SignInAsync(user, isPersistent: false);

                // Redirect to a success page or home page after verification
                return RedirectToAction("Index", "Home", new { area = "Customer" }); // Or redirect wherever you want
            }
            else
            {
                ModelState.AddModelError(string.Empty, "Invalid OTP.");
                return Page();
            }
        }
    }
}
