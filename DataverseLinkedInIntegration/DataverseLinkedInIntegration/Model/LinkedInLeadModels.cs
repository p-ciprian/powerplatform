using System.Text.Json.Serialization;
using System.Collections.Generic;
using System;

namespace DataverseLinkedInIntegration.Model
{
    public class LinkedInLeadActionPayload
    {
        [JsonPropertyName("owner")]
        public OwnerInfo Owner { get; set; }

        [JsonPropertyName("occurredAt")]
        public long OccurredAt { get; set; }

        [JsonPropertyName("leadAction")]
        public string LeadAction { get; set; }

        [JsonPropertyName("leadGenForm")]
        public string LeadGenForm { get; set; }

        [JsonPropertyName("leadType")]
        public string LeadType { get; set; }

        [JsonPropertyName("type")]
        public string Type { get; set; }

        [JsonPropertyName("leadGenFormResponse")]
        public string LeadGenFormResponse { get; set; }

        [JsonPropertyName("associatedEntity")]
        public AssociatedEntityInfo AssociatedEntity { get; set; }

        public DateTimeOffset? OccurredAtAsDateTimeOffset =>
            OccurredAt > 0 ? DateTimeOffset.FromUnixTimeMilliseconds(OccurredAt) : null;
    }

    public class OwnerInfo
    {
        [JsonPropertyName("sponsoredAccount")]
        public string SponsoredAccount { get; set; }
    }

    public class AssociatedEntityInfo
    {
        [JsonPropertyName("sponsoredCreative")]
        public string SponsoredCreative { get; set; }
    }

    /// <summary>
    /// Matches the LinkedIn Lead Gen Response payload.
    /// </summary>
    public class LinkedInLeadFormResponse
    {
        [JsonPropertyName("id")]
        public string Id { get; set; }

        [JsonPropertyName("versionedLeadGenFormUrn")]
        public string VersionedLeadGenFormUrn { get; set; }

        [JsonPropertyName("submittedAt")]
        public long SubmittedAt { get; set; }

        [JsonPropertyName("leadType")]
        public string LeadType { get; set; }

        [JsonPropertyName("testLead")]
        public bool TestLead { get; set; }

        [JsonPropertyName("formResponse")]
        public FormResponseData FormResponse { get; set; }

        [JsonPropertyName("owner")]
        public OwnerInfo OwnerDetails { get; set; }

        public DateTimeOffset? SubmittedAtAsDateTimeOffset =>
            SubmittedAt > 0 ? DateTimeOffset.FromUnixTimeMilliseconds(SubmittedAt) : null;
    }

    public class FormResponseData
    {
        [JsonPropertyName("answers")]
        public List<LeadAnswer> Answers { get; set; } = new List<LeadAnswer>();

        [JsonPropertyName("consentResponses")]
        public List<object> ConsentResponses { get; set; }
    }

    public class LeadAnswer
    {
        [JsonPropertyName("questionId")]
        public long QuestionId { get; set; }

        [JsonPropertyName("answerDetails")]
        public AnswerDetails AnswerDetails { get; set; }
    }

    public class AnswerDetails
    {
        [JsonPropertyName("textQuestionAnswer")]
        public TextQuestionAnswer TextQuestionAnswer { get; set; }
    }

    public class TextQuestionAnswer
    {
        [JsonPropertyName("answer")]
        public string Answer { get; set; }
    }

    public class EnrichedLinkedInLead
    {
        public LinkedInLeadActionPayload WebhookPayload { get; set; }
        public LinkedInLeadFormResponse FormResponse { get; set; }

        public static EnrichedLinkedInLead Create(LinkedInLeadActionPayload payload, LinkedInLeadFormResponse response)
        {
            return new EnrichedLinkedInLead
            {
                WebhookPayload = payload,
                FormResponse = response
            };
        }
    }
}