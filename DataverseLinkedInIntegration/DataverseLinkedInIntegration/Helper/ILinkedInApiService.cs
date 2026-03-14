using System.Threading.Tasks;

namespace DataverseLinkedInIntegration.Helper
{
    /// <summary>
    /// Interface for interacting with LinkedIn APIs using OAuth2 access tokens.
    /// </summary>
    public interface ILinkedInApiService
    {
        /// <summary>
        /// Gets the access token from secure storage or environment.
        /// </summary>
        Task<string> GetAccessTokenAsync();

        /// <summary>
        /// Fetches lead form response details from LinkedIn using the access token.
        /// </summary>
        Task<string> GetLeadFormResponseAsync(string leadGenFormResponseUrn);
    }
}
