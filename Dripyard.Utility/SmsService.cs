using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Twilio;
using Twilio.Rest.Api.V2010.Account;
using Twilio.Types;

namespace Dripyard.Utility
{
    public class SmsService
    {
        private readonly IConfiguration _config;

        // Constructor to inject IConfiguration (your appsettings.json)
        public SmsService(IConfiguration config)
        {
            _config = config;
            // Initialize Twilio with SID and Auth Token
            TwilioClient.Init(
                _config["Twilio:AccountSID"],
                _config["Twilio:AuthToken"]
            );
        }
        public async Task SendSmsAsync(string toPhone, string message)
        {
            await MessageResource.CreateAsync(
              body: message,
              from: new PhoneNumber(_config["Twilio:PhoneNumber"]),
              to: new PhoneNumber(toPhone)
            );
        }
    }
}
