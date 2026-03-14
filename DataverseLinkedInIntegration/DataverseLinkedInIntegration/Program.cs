using Azure.Messaging.ServiceBus;
using DataverseLinkedInIntegration.Helper;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var host = new HostBuilder()
    .ConfigureFunctionsWebApplication()
    .ConfigureServices(services =>
    {
        services.AddApplicationInsightsTelemetryWorkerService();
        services.ConfigureFunctionsApplicationInsights();

        var sbConnection = Environment.GetEnvironmentVariable("servicebusconnectionstring");

        if (string.IsNullOrWhiteSpace(sbConnection))
        {
            throw new InvalidOperationException("Missing app setting 'servicebusconnectionstring'.");
        }

        services.AddSingleton(new ServiceBusClient(sbConnection));
        services.AddSingleton<IDynamics365Service, Dynamics365Service>();

        // Register LinkedIn API Service
        services.AddHttpClient<ILinkedInApiService, LinkedInApiService>();

    })
    .Build();

host.Run();