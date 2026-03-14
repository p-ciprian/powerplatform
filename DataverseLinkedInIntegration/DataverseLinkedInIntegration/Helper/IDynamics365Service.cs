using Microsoft.Xrm.Sdk;


public interface IDynamics365Service
{
    IOrganizationService GetServiceClient();
}
