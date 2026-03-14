using System;
using System.Threading.Tasks;
using Azure.Messaging.ServiceBus;
using DataverseLinkedInIntegration.Helper;
using DataverseLinkedInIntegration.Model;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using Microsoft.Xrm.Sdk;
using Newtonsoft.Json;

namespace DataverseLinkedInIntegration.LinkedInIntegration.Azure
{
    public class LinkedInLeadImporter
    {
        private readonly ILogger<LinkedInLeadImporter> _logger;
        private readonly IDynamics365Service _dynamics365Service;
        private readonly ILinkedInApiService _linkedInApiService;

        public LinkedInLeadImporter(ILoggerFactory loggerFactory, IDynamics365Service dynamics365Service, ILinkedInApiService linkedInApiService)
        {
            _logger = loggerFactory.CreateLogger<LinkedInLeadImporter>();
            _dynamics365Service = dynamics365Service;
            _linkedInApiService = linkedInApiService;
        }

        [Function("LinkedInLeadImorter")]
        public async Task Run([ServiceBusTrigger("%topic_name_linkedin%", "%subscription_name_linkedin_lead%", Connection = "servicebusconnectionstring")] ServiceBusReceivedMessage receivedMessage, ServiceBusMessageActions messageActions)
        {
            string messageBody = receivedMessage?.Body?.ToString();

            _logger.LogInformation("=================================");
            _logger.LogInformation("LinkedIn Lead Message Received! Starting Process...");
            _logger.LogInformation("=================================");

            try
            {
                if (string.IsNullOrEmpty(messageBody))
                {
                    throw new InvalidOperationException("Service Bus message body is empty.");
                }

                _logger.LogDebug("Message payload: {Payload}", messageBody);

                // Parse the webhook payload
                var webhookPayload = JsonConvert.DeserializeObject<LinkedInLeadActionPayload>(messageBody);

                if (webhookPayload == null)
                {
                    throw new InvalidOperationException("Failed to deserialize webhook payload.");
                }

                string rawUrn = webhookPayload.LeadGenFormResponse; // "urn:li:leadGenFormResponse:582fbb2a-4f04-4c7c-a390-74b11cbee4cd-3"

                // Extract everything after the last colon
                string leadId = rawUrn.Substring(rawUrn.LastIndexOf(':') + 1);

                _logger.LogInformation("Extracted Lead ID: {LeadId}", leadId);

                // Now use the clean ID for your API call
                var leadFormResponse = await FetchLeadDataFromLinkedIn(leadId);

                if (leadFormResponse == null)
                {
                    throw new InvalidOperationException("Failed to retrieve lead data from LinkedIn API.");
                }

                // Get D365 service client
                IOrganizationService service = _dynamics365Service.GetServiceClient();

                // Process the enriched lead data
                await ImportLinkedInLeadWorker.ExecuteAsync(service, _logger, leadFormResponse);

                // Complete the message
                await messageActions.CompleteMessageAsync(receivedMessage);

                _logger.LogInformation("LinkedIn Lead Import Process Completed Successfully");
                _logger.LogInformation("=================================");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while processing the LinkedIn lead. Message: {ExceptionMessage}", ex.Message);

                // Optionally: Deadletter the message if processing fails
                // await messageActions.DeadLetterMessageAsync(receivedMessage);

                throw; // Re-throw to trigger retry logic or deadletter via Service Bus configuration
            }
        }

        /// <summary>
        /// Fetches detailed lead information from LinkedIn API using the lead form response URN.
        /// </summary>
        private async Task<LinkedInLeadFormResponse> FetchLeadDataFromLinkedIn(string leadGenFormResponseUrn)
        {
            try
            {
                _logger.LogInformation("Fetching lead data from LinkedIn API for URN: {Urn}", leadGenFormResponseUrn);

                // Call LinkedIn API to get full lead details
                var responseJson = await _linkedInApiService.GetLeadFormResponseAsync(leadGenFormResponseUrn);

                if (string.IsNullOrEmpty(responseJson))
                {
                    _logger.LogWarning("Empty response from LinkedIn API for URN: {Urn}", leadGenFormResponseUrn);
                    return null;
                }

                // Deserialize the response
                var leadFormResponse = JsonConvert.DeserializeObject<LinkedInLeadFormResponse>(responseJson);

                if (leadFormResponse == null)
                {
                    _logger.LogWarning("Failed to deserialize LinkedIn lead form response for URN: {Urn}", leadGenFormResponseUrn);
                    return null;
                }

                return leadFormResponse;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching lead data from LinkedIn API. URN: {Urn}", leadGenFormResponseUrn);
                throw;
            }
        }
    }
}
