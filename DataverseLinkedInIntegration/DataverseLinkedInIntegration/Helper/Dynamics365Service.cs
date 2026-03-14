using Azure.Core;
using Azure.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.PowerPlatform.Dataverse.Client;
using Microsoft.Xrm.Sdk;

public class Dynamics365Service : IDynamics365Service
{
    private readonly ServiceClient _serviceClient;
    private readonly ILogger<Dynamics365Service> _logger;
    private readonly TokenCredential _credential;
    private readonly string _environment;
    private readonly string _clientId;
    private AccessToken _cachedToken;
    private readonly SemaphoreSlim _tokenSemaphore = new(1, 1);

    public Dynamics365Service(IConfiguration configuration, ILogger<Dynamics365Service> logger)
    {
        _logger = logger;

        try
        {
            _environment = Environment.GetEnvironmentVariable("dataverse_url");
            _clientId = Environment.GetEnvironmentVariable("AZURE_CLIENT_ID");

            //_credential = new ManagedIdentityCredential(_clientId);

            _credential = new DefaultAzureCredential();

            _serviceClient = null; 

            //if (string.IsNullOrEmpty(_environment))
            //{
            //    throw new InvalidOperationException("Dataverse URL environment variable is not set.");
            //}

            //_serviceClient = new ServiceClient(tokenProviderFunction: async (input) => await GetValidTokenAsync(), instanceUrl: new Uri(_environment), useUniqueInstance: false);

            //if (!_serviceClient.IsReady)
            //{
            //    throw new InvalidOperationException("Service client is not ready.");
            //}
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to initialize ServiceClient.");
            throw;
        }
    }

    public IOrganizationService GetServiceClient()
    {
        return _serviceClient;
    }

    private async Task<string> GetValidTokenAsync()
    {
        await _tokenSemaphore.WaitAsync();
        try
        {
            if (string.IsNullOrEmpty(_cachedToken.Token) || _cachedToken.ExpiresOn <= DateTimeOffset.UtcNow.AddMinutes(5))
            {
                _cachedToken = await _credential.GetTokenAsync(new TokenRequestContext(new[] { $"{_environment}/.default" }), CancellationToken.None);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving token.");
            throw;
        }
        finally
        {
            _tokenSemaphore.Release();
        }

        return _cachedToken.Token;
    }
}
