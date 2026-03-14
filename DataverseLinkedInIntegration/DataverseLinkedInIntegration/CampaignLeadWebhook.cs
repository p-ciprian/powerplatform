using System;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Azure.Messaging.ServiceBus;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;

namespace DataverseLinkedInIntegration.Azure
{
    public class CampaignLeadWebhook
    {
        private readonly ILogger<CampaignLeadWebhook> _logger;
        private readonly ServiceBusClient _sbClient;
        private readonly string _topic;

        public CampaignLeadWebhook(ILogger<CampaignLeadWebhook> logger, ServiceBusClient sbClient)
        {
            _logger = logger;
            _sbClient = sbClient;

            _topic = Environment.GetEnvironmentVariable("topic_name_linkedin")
                     ?? throw new InvalidOperationException("Missing app setting 'topic_name_linkedin'.");
        }

        [Function("CampaignLeadWebhook")]
        public async Task<HttpResponseData> Run([HttpTrigger(AuthorizationLevel.Function, "get", "post")] HttpRequestData req)
        {
            _logger.LogInformation("CampaignLeadWebhook function triggered. Method: {Method}", "CampaignLeadWebhook");

            // LinkedIn webhook validation (GET with challengeCode)
            if (req.Method == "GET" && req.Url.Query.Contains("challengeCode"))
            {
                var query = System.Web.HttpUtility.ParseQueryString(req.Url.Query);
                var challengeCode = query["challengeCode"];

                if (string.IsNullOrWhiteSpace(challengeCode))
                {
                    _logger.LogWarning("Validation request missing 'challengeCode' query parameter.");
                    var bad = req.CreateResponse(HttpStatusCode.BadRequest);
                    await bad.WriteStringAsync("Missing query parameter 'challengeCode'.", Encoding.UTF8);
                    return bad;
                }

                _logger.LogInformation("Challenge code {challenge code}:", challengeCode);

                var applicationId = query["applicationId"];
                if (!string.IsNullOrEmpty(applicationId))
                {
                    _logger.LogDebug("Validation request contains applicationId={ApplicationId}.", applicationId);
                }

                var clientSecret = Environment.GetEnvironmentVariable("linkedin_client_secret");
                if (string.IsNullOrEmpty(clientSecret))
                {
                    _logger.LogError("Missing app setting 'linkedin_client_secret'.");
                    return req.CreateResponse(HttpStatusCode.InternalServerError);
                }

                string challengeResponse;
                using (var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(clientSecret)))
                {
                    var signatureBytes = hmac.ComputeHash(Encoding.UTF8.GetBytes(challengeCode));
                    challengeResponse = ConvertToLowerHex(signatureBytes);
                }

                _logger.LogInformation("Challenge response {challenge response}:", challengeResponse);

                var payload = new
                {
                    challengeCode,
                    challengeResponse
                };


                var http = req.CreateResponse(HttpStatusCode.OK);
                http.Headers.Add("Content-Type", "application/json");
                await http.WriteStringAsync(JsonSerializer.Serialize(payload), Encoding.UTF8);

                _logger.LogInformation("Validation response generated and returned.");
                return http; // No Service Bus send on validation

            }

            // Handle actual lead payload (POST)
            _logger.LogInformation("Processing LinkedIn lead payload POST request.");
            string body;
            using (var reader = new StreamReader(req.Body, Encoding.UTF8))
            {
                body = await reader.ReadToEndAsync();
            }

            _logger.LogInformation("Received LinkedIn lead payload: {Payload}", body);

            await using var sender = _sbClient.CreateSender(_topic);
            _logger.LogInformation("Created Service Bus sender for topic: {Topic}", _topic);

            var msg = new ServiceBusMessage(body)
            {
                ContentType = "application/json",
                Subject = "linkedin.campaign.lead"
            };

            // Add custom property for subscription filter
            msg.ApplicationProperties["operation_identifier"] = "campaignlead";
            _logger.LogInformation("Sending message to Service Bus with operation_identifier: campaignlead");

            await sender.SendMessageAsync(msg);
            _logger.LogInformation("Message sent to Service Bus topic: {Topic}", _topic);

            var ok = req.CreateResponse(HttpStatusCode.OK);
            await ok.WriteStringAsync("OK");
            return ok;

        }

        private static string ConvertToLowerHex(byte[] bytes) => BitConverter.ToString(bytes).Replace("-", "").ToLowerInvariant();

    }
}