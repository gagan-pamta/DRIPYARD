using Dripyard.Utility;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Twilio;
using Twilio.Rest.Api.V2010.Account;
using Twilio.TwiML;
using Twilio.Types;

public class CallService
{
    private readonly IConfiguration _config;

    // Constructor to inject IConfiguration (your appsettings.json)
    public CallService(IConfiguration config)
    {
        _config = config;
        // Initialize Twilio with SID and Auth Token
        TwilioClient.Init(
            _config["Twilio:AccountSID"],
            _config["Twilio:AuthToken"]
        );
    }

    public async Task MakeCallAsync(string toPhone, string message)
    {
        var response = new VoiceResponse();
        response.Say(message, voice: "alice");

        await CallResource.CreateAsync(
          to: new PhoneNumber(toPhone),
          from: new PhoneNumber(_config["Twilio:PhoneNumber"]),
          twiml: new Twiml(response.ToString())
        );
    }
}