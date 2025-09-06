using NSwag;
using NSwag.Generation.Processors.Security;

namespace NoteAgent.Infrastructure;

public class SwaggerConfig
{
    public static void AddSwagger(IServiceCollection services)
    {
            services.AddOpenApiDocument(config =>
            {
                config.Title = "Your API";
                config.Version = "v1";
                config.Description = "API documentation with NSwag";

                // Add JWT Bearer authentication
                config.AddSecurity("bearer", Enumerable.Empty<string>(), new OpenApiSecurityScheme
                {
                    Type = OpenApiSecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                    Description = "Input your JWT Bearer token in this format: Bearer {your token here} to access this API"
                });

                config.OperationProcessors.Add(
                    new AspNetCoreOperationSecurityScopeProcessor("bearer"));
            });
        
    }
}