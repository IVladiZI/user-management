using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using System.Net;
using System.Text.RegularExpressions;
using UserManagement.Application.Exceptions;
using UserManagement.Domain.Errors;
using UserManagement.Domain.Exceptions;

namespace UserManagement.Api.ProblemHandling;

public interface IExceptionToProblemDetailsMapper
{
    ProblemDetails Map(HttpContext context, Exception ex);
}

public class ExceptionToProblemDetailsMapper : IExceptionToProblemDetailsMapper
{
    private readonly ProblemDetailsFactory _factory;

    public ExceptionToProblemDetailsMapper(ProblemDetailsFactory factory)
    {
        _factory = factory;
    }

    public ProblemDetails Map(HttpContext context, Exception ex)
    {
        return ex switch
        {
            TimeoutException => _factory.CreateProblemDetails(
                context, (int)HttpStatusCode.GatewayTimeout,
                "Tiempo de espera excedido",
                detail: "El servicio de base de datos no respondió a tiempo."),
            NpgsqlException => _factory.CreateProblemDetails(
                context, (int)HttpStatusCode.BadGateway,
                "Error de conexión a la base de datos",
                detail: "No fue posible conectar con PostgreSQL."),
            DbUpdateException => _factory.CreateProblemDetails(
                context, (int)HttpStatusCode.Conflict,
                "Error al actualizar datos",
                detail: "Ocurrió un problema al persistir cambios."),

            ValidationException vex =>
                BuildValidationProblemDetails(context, vex),

            BusinessException bex when bex.ErrorCode == BusinessErrorCode.UserNotFound => new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Business validation error",
                Detail = bex.Message,
                Type = $"https://yourdomain.com/errors/{bex.ErrorCode}",
                Instance = context.Request.Path
            },

            BusinessException bex => new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Business validation error",
                Detail = bex.Message,
                Type = $"https://yourdomain.com/errors/{bex.ErrorCode}",
                Instance = context.Request.Path
            },

            _ => _factory.CreateProblemDetails(
                context, (int)HttpStatusCode.InternalServerError,
                "Error interno del servidor",
                detail: "Ocurrió un error inesperado.")
        };
    }

    private static readonly Regex PlaceholderRegex = new(@"\{\d+\}", RegexOptions.Compiled);
    private static readonly Regex DoubleSpaceRegex = new(@"\s{2,}", RegexOptions.Compiled);

    private static ProblemDetails BuildValidationProblemDetails(HttpContext context, ValidationException vex)
    {
        var pd = new ProblemDetails
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "Validation errors",
            Detail = "Se encontraron errores de validación",
            Type = "https://yourdomain.com/errors/validation",
            Instance = context.Request.Path
        };

        pd.Extensions["errors"] = vex.Errors
            .Select(e =>
            {
                var template = BusinessErrorMessages.Messages.TryGetValue(e.Code, out var tmpl) ? tmpl : e.Detail ?? e.Code.ToString();
                string message;
                if (!string.IsNullOrWhiteSpace(e.Detail))
                {
                    try
                    {
                        message = string.Format(template, e.Detail);
                    }
                    catch
                    {
                        message = $"{template} {e.Detail}";
                    }
                }
                else
                {
                    // Limpiar placeholders si no hay detalle
                    var cleaned = PlaceholderRegex.Replace(template, string.Empty);
                    cleaned = DoubleSpaceRegex.Replace(cleaned, " ").Trim();
                    message = cleaned;
                }

                return new { code = e.Code.ToString(), message, detail = e.Detail };
            })
            .ToArray();

        return pd;
    }
}