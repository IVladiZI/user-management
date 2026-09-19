using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using UserManagement.Domain.Common;

namespace UserManagement.Api.Filters;

public class ResultToActionResultFilter : IAsyncResultFilter
{
    public async Task OnResultExecutionAsync(ResultExecutingContext context, ResultExecutionDelegate next)
    {
        object? returned = null;
        if (context.Result is ObjectResult orr) returned = orr.Value;
        else if (context.Result is JsonResult jr) returned = jr.Value;

        if (returned is null)
        {
            await next();
            return;
        }

        var type = returned.GetType();
        if (!type.IsGenericType || type.GetGenericTypeDefinition() != typeof(Result<,>))
        {
            await next();
            return;
        }

        var isSuccess = (bool)type.GetProperty("IsSuccess")!.GetValue(returned)!;
        var value = type.GetProperty("Value")!.GetValue(returned);
        var error = type.GetProperty("Error")!.GetValue(returned);

        if (!isSuccess)
        {
            var pd = new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Validation errors",
                Detail = "Se encontraron errores de validación",
                Type = "https://yourdomain.com/errors/validation",
                Instance = context.HttpContext.Request.Path
            };

            pd.Extensions["errors"] = ConvertErrorsToSerializable(error);

            context.Result = new ObjectResult(pd) { StatusCode = StatusCodes.Status400BadRequest };
            // Ejecutar el resultado para que se escriba en el response body
            await next();
            return;
        }

        var createdAttr = context.ActionDescriptor.EndpointMetadata
    .OfType<UserManagement.Api.Attributes.CreatedOnSuccessAttribute>()
    .FirstOrDefault();

        if (createdAttr is not null && value is not null)
        {
            // Solo generar CreatedAtAction si el Value es un Guid
            if (value is Guid idValue)
            {
                var controller = context.Controller as ControllerBase;
                if (controller is not null)
                {
                    var routeValues = new { id = idValue };
                    context.Result = controller.CreatedAtAction(createdAttr.ActionName, routeValues, new { Id = idValue });
                    // Ejecutar el resultado para que se escriba en el response body
                    await next();
                    return;
                }
            }
            // Si value no es Guid, no crear CreatedAtAction; se seguirá con Ok(value) más abajo
        }

        context.Result = new OkObjectResult(value);
        await next();
        return;
    }

    private static object ConvertErrorsToSerializable(object? errorObj)
    {
        if (errorObj is null) return Array.Empty<object>();

        if (errorObj is System.Collections.IEnumerable enumerable)
        {
            var list = new List<object>();
            foreach (var item in enumerable)
            {
                var itType = item.GetType();
                var codeProp = itType.GetProperty("Code");
                var detailProp = itType.GetProperty("Detail");
                var codeVal = codeProp?.GetValue(item)?.ToString() ?? item.ToString();
                var detailVal = detailProp?.GetValue(item)?.ToString();
                list.Add(new { code = codeVal, detail = detailVal });
            }
            return list.ToArray();
        }

        var t = errorObj.GetType();
        var cp = t.GetProperty("Code");
        var dp = t.GetProperty("Detail");
        return new[] { new { code = cp?.GetValue(errorObj)?.ToString() ?? errorObj.ToString(), detail = dp?.GetValue(errorObj)?.ToString() } };
    }
}