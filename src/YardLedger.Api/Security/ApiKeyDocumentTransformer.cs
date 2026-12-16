using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace YardLedger.Api.Security;

public sealed class ApiKeyDocumentTransformer : IOpenApiDocumentTransformer
{
    public Task TransformAsync(
        OpenApiDocument document,
        OpenApiDocumentTransformerContext context,
        CancellationToken cancellationToken)
    {
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??=
            new Dictionary<string, IOpenApiSecurityScheme>();

        document.Components.SecuritySchemes[ApiKeyHandler.SchemeName] =
            new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.ApiKey,
                Name = ApiKeyHandler.HeaderName,
                In = ParameterLocation.Header,
                Description = "Operator API key."
            };

        document.Security =
        [
            new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference(
                    ApiKeyHandler.SchemeName, document)] = []
            }
        ];

        return Task.CompletedTask;
    }
}
