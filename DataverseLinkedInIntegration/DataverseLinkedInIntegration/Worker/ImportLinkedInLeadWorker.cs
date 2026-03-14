using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;
using DataverseLinkedInIntegration.Model;
using Microsoft.Extensions.Logging;
using Microsoft.Xrm.Sdk;

internal static class ImportLinkedInLeadWorker
{
    /// <summary>
    /// Executes the lead import process with enriched LinkedIn data.
    /// </summary>
    /// <param name="service">Dynamics 365 organization service client</param>
    /// <param name="logger">Logger instance</param>
    /// <param name="linkedinLeadFormResponse">Enriched lead data containing webhook payload and form response</param>
    public static async Task ExecuteAsync(IOrganizationService service, ILogger logger, LinkedInLeadFormResponse  linkedinLeadFormResponse)
    {
        logger.LogInformation("Processing LinkedIn lead import.");

        try
        {
            // Validate required data
            if (linkedinLeadFormResponse?.FormResponse == null)
            {
                throw new InvalidOperationException("Form response data is missing.");
            }

            logger.LogInformation($"LinkedIn lead data:");
            
            logger.LogInformation(JsonSerializer.Serialize(linkedinLeadFormResponse.FormResponse));

            //// Create Lead entity
            //var lead = MapToLeadEntity(enrichedLead);

            //// Create the lead in Dynamics 365
            //var leadId = service.Create(lead);
            //logger.LogInformation("Lead created successfully in Dynamics 365. ID: {LeadId}", leadId);

            //// Log import summary
            //LogImportSummary(logger, enrichedLead, leadId);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error during LinkedIn lead import. Lead ID: {LeadId}", 
                linkedinLeadFormResponse?.Id);
            throw;
        }
    }

    /// <summary>
    /// Maps enriched LinkedIn lead data to a Dynamics 365 Lead entity.
    /// </summary>
    private static Entity MapToLeadEntity(LinkedInLeadFormResponse  linkedInLeadFormResponse)
    {
        var lead = new Entity("lead")
        {
            // Required fields
            ["firstname"] = linkedInLeadFormResponse.FormResponse.Answers[0]?.AnswerDetails?.TextQuestionAnswer?.Answer ?? "Unknown",
            ["lastname"] = linkedInLeadFormResponse.FormResponse.Answers[1]?.AnswerDetails?.TextQuestionAnswer?.Answer ?? "Unknown",
            ["email"] = linkedInLeadFormResponse.FormResponse.Answers[2]?.AnswerDetails?.TextQuestionAnswer?.Answer ?? "Unknown"
        };

        return lead;
    }
}

