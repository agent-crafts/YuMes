using YuMes.Domain.Enums;

namespace YuMes.Web.ViewModels.Integrations;

public sealed record McpIntegrationFieldsModel(string IdPrefix, string? Name, string? Endpoint,
    McpAuthenticationType AuthenticationType, string? Icon);
