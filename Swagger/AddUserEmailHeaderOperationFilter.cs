using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace NewsAgency.Api;

public class AddUserEmailHeaderOperationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        operation.Parameters ??= new List<OpenApiParameter>();

        var alreadyAdded = operation.Parameters.Any(parameter =>
            string.Equals(parameter.Name, "X-User-Email", StringComparison.OrdinalIgnoreCase) &&
            parameter.In == ParameterLocation.Header);

        if (alreadyAdded)
        {
            return;
        }

        operation.Parameters.Add(new OpenApiParameter
        {
            Name = "X-User-Email",
            In = ParameterLocation.Header,
            Required = false,
            Schema = new OpenApiSchema
            {
                Type = "string",
                Format = "email"
            }
        });
    }
}

