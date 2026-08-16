using Twilio;
using Twilio.Rest.Api.V2010.Account;
using Twilio.Types;
using Microsoft.Extensions.Configuration;
using System.Threading.Tasks;

namespace Dripyard.Utility
{
    public class TwilioService
    {
        private readonly IConfiguration _config;

        // Constructor to inject IConfiguration (your appsettings.json)
        public TwilioService(IConfiguration config)
        {
            _config = config;
            // Initialize Twilio with SID and Auth Token
            TwilioClient.Init(
                _config["Twilio:AccountSID"],
                _config["Twilio:AuthToken"]
            );
        }

        // Method to send OTP
        public async Task SendOtpAsync(string toPhoneNumber, string otp)
        {
            var message = await MessageResource.CreateAsync(
                to: new PhoneNumber(toPhoneNumber),
                from: new PhoneNumber(_config["Twilio:PhoneNumber"]),
                body: $"Your OTP for Dripyard is: {otp}"
            );
        }
    }
}
