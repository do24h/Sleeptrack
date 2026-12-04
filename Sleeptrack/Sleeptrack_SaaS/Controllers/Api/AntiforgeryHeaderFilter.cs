using Microsoft.AspNetCore.Antiforgery;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Sleeptrack_SaaS.Controllers.Api;

public sealed class AntiforgeryHeaderFilter(IOptions<AntiforgeryOptions> antiforgery,
    IStringLocalizer<SharedResource> localizer) : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        if (context.ApiDescription.HttpMethod is not ("POST" or "PUT" or "PATCH" or "DELETE"))
            return;

        operation.Parameters ??= [];
        operation.Parameters.Add(new OpenApiParameter
        {
            Name = antiforgery.Value.HeaderName,
            In = ParameterLocation.Header,
            Required = true,
            Description = localizer["Api.AntiforgeryHeader"],
            Schema = new OpenApiSchema { Type = JsonSchemaType.String }
        });
    }
}
