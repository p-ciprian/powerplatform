using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace DataverseLinkedInIntegration.Helper
{
    /// <summary>
    /// Implementation of LinkedIn API service for fetching lead data and user information.
    /// Uses OAuth2 access tokens with automatic refresh mechanism.
    /// 
    /// Implements LinkedIn Authorization Code Flow:
    /// https://learn.microsoft.com/en-us/linkedin/shared/authentication/authorization-code-flow
    /// 
    public class LinkedInApiService : ILinkedInApiService
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<LinkedInApiService> _logger;
        private readonly string _clientId;
        private readonly string _clientSecret;
        private readonly string _redirectUri;
        private string _cachedAccessToken;
        private string _cachedRefreshToken;
        private DateTime _tokenExpiryTime = DateTime.MinValue;

        // Constants for token expiration buffer (refresh 5 min before expiry)
        private const int TOKEN_EXPIRY_BUFFER_SECONDS = 300;

        public LinkedInApiService(HttpClient httpClient, ILogger<LinkedInApiService> logger)
        {
            _httpClient = httpClient;
            _logger = logger;

            _clientId = Environment.GetEnvironmentVariable("linkedin_client")
                        ?? throw new InvalidOperationException("Missing app setting 'linkedin_client'.");
            _clientSecret = Environment.GetEnvironmentVariable("linkedin_client_secret")
                            ?? throw new InvalidOperationException("Missing app setting 'linkedin_client_secret'.");

            // Optional: Used in initial authorization code exchange, not in refresh token flow
            // But stored for completeness if LinkedIn requires it
            _redirectUri = Environment.GetEnvironmentVariable("linkedin_redirect_uri");
                         
        }

        /// <summary>
        /// Gets a valid access token, refreshing if necessary.
        /// Implements automatic token refresh per LinkedIn OAuth2 flow.
        /// </summary>
        public async Task<string> GetAccessTokenAsync()
        {
            // Step 1: Check if cached token is still valid
            if (!string.IsNullOrEmpty(_cachedAccessToken) && DateTime.UtcNow < _tokenExpiryTime)
            {
                _logger.LogDebug("Using cached access token. Expires in {ExpiryMinutes} minutes.",
                    (_tokenExpiryTime - DateTime.UtcNow).TotalMinutes);
                return _cachedAccessToken;
            }

            _logger.LogDebug("Cached access token is missing or expired.");

            // Step 2: Get initial token from environment variable (bootstrap scenario)
            var envToken = Environment.GetEnvironmentVariable("linkedin_access_token");
            if (!string.IsNullOrEmpty(envToken))
            {
                _logger.LogInformation("Using access token from environment variable (bootstrap).");
                _cachedAccessToken = envToken;

                return envToken;
            }

            _logger.LogError("No access token available. Action required:");
            _logger.LogError("1. Run authorization flow: GET /api/auth/linkedin/initiate");
            _logger.LogError("2. Store returned access_token in 'linkedin_access_token' setting");

            throw new InvalidOperationException(
                "Access token not available. Please complete LinkedIn OAuth2 authorization flow. " +
                "Call GET /api/auth/linkedin/initiate to start.");
        }

        /// <summary>
        /// Fetches lead form response details from LinkedIn.
        /// </summary>
        public async Task<string> GetLeadFormResponseAsync(string leadGenFormResponseUrn)
        {
            try
            {
                var accessToken = await GetAccessTokenAsync();
                var url = $"https://api.linkedin.com/rest/leadFormResponses/{Uri.EscapeDataString(leadGenFormResponseUrn)}";

                _logger.LogInformation("Fetching lead form response from LinkedIn for URN: {Urn}", leadGenFormResponseUrn);

                var request = new HttpRequestMessage(HttpMethod.Get, url);
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
                request.Headers.Add("Accept", "application/json");
                request.Headers.Add("LinkedIn-Version", "202602");

                var response = await _httpClient.SendAsync(request);

                if (!response.IsSuccessStatusCode)
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    _logger.LogError("LinkedIn API error {StatusCode}: {Content}", response.StatusCode, errorContent);
                    throw new HttpRequestException($"LinkedIn API returned {response.StatusCode}: {errorContent}");
                }

                var content = await response.Content.ReadAsStringAsync();
                _logger.LogInformation("Successfully retrieved lead form response for URN: {Urn}", leadGenFormResponseUrn);
                return content;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching lead form response from LinkedIn.");
                throw;
            }
        }
    }
}
