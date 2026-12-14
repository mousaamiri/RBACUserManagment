using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace RbacUserManagement.Api.Infrastructure;

public sealed class SwaggerAuthorizeOperationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        var metadata = context.ApiDescription.ActionDescriptor.EndpointMetadata;
        if (metadata is null ||
            !metadata.OfType<IAuthorizeData>().Any() ||
            metadata.OfType<IAllowAnonymous>().Any())
            return;

        var security = operation.Security ??= new List<OpenApiSecurityRequirement>();
        security.Add(new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference("Bearer", context.Document)] = []
        });
        var responses = operation.Responses ??= new OpenApiResponses();
        responses.TryAdd("401", new OpenApiResponse { Description = "Unauthorized" });
        responses.TryAdd("403", new OpenApiResponse { Description = "Forbidden" });
    }
}
