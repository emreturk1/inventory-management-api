using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace InventoryApi.OpenApi;

public class SwaggerDocumentTransformer
    : IOpenApiDocumentTransformer
{
    public Task TransformAsync(
        OpenApiDocument document,
        OpenApiDocumentTransformerContext context,
        CancellationToken cancellationToken)
    {
        document.Info = new OpenApiInfo
        {
            Title = "Inventory Management API",
            Version = "v1.0",
            Description =
                "RESTful inventory management API built with " +
                "ASP.NET Core, Entity Framework Core and SQLite. " +
                "Supports product management, categories, " +
                "stock tracking and JWT authentication."
        };

        // Configure JWT Bearer authentication
        document.Components ??= new OpenApiComponents();

        document.Components.SecuritySchemes ??=
            new Dictionary<string, IOpenApiSecurityScheme>();

        document.Components.SecuritySchemes["Bearer"] =
            new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                Description = "Enter your JWT access token."
            };

        // Apply security requirements to protected endpoints
        foreach (var path in document.Paths)
        {
            if (string.Equals(
                path.Key,
                "/api/auth/login",
                StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (path.Value.Operations == null)
            {
                continue;
            }

            foreach (var operation in path.Value.Operations.Values)
            {
                operation.Security ??=
                    new List<OpenApiSecurityRequirement>();

                operation.Security.Add(
                    new OpenApiSecurityRequirement
                    {
                        [new OpenApiSecuritySchemeReference(
                            "Bearer", document)] = []
                    });
            }
        }

        return Task.CompletedTask;
    }
}