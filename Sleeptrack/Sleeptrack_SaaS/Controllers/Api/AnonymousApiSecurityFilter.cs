using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Sleeptrack_SaaS.Controllers.Api;

/// <summary>Prevents Swagger from marking explicitly anonymous endpoints as requiring OAuth.</summary>
public sealed class AnonymousApiSecurityFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        var allowsAnonymous = context.MethodInfo.IsDefined(typeof(AllowAnonymousAttribute), inherit: true) ||
            context.MethodInfo.DeclaringType?.IsDefined(typeof(AllowAnonymousAttribute), inherit: true) == true;

        if (allowsAnonymous)
            operation.Security = [];
    }
}
