using Microsoft.AspNetCore.Mvc;
using UserManagement.Api.Attributes;
using UserManagement.Api.Mappings;
using UserManagement.Application.Common.Mediator;
using UserManagement.Application.Exceptions;
using UserManagement.Application.Users.Commands.RegisterUser;
using UserManagement.Application.Users.Queries;
using UserManagement.Contracts.Users;
using UserManagement.Domain.Common;

namespace UserManagement.Api.Controllers
{
    /// <summary>
    /// Controlador para la gestión de usuarios.
    /// Proporciona endpoints para registrar y consultar usuarios.
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    public class UsersController(ISender sender) : ControllerBase
    {
        private readonly ISender _sender = sender;

        [HttpPost]
        [CreatedOnSuccess(nameof(GetUserById))]
        public async Task<ActionResult<Result<Guid, ValidationError[]>>> RegisterUser([FromBody] CreateUserRequest request, CancellationToken ct)
        {
            var result = await _sender.Send(new RegisterUserCommand
            {
                Name = request.Name,
                LastName = request.LastName,
                SecondLastName = request.SecondLastName,
                DocumentNumber = request.DocumentNumber,
                Email = request.Email,
                BirthDate = request.BirthDate
            }, ct);

            // Devolver directamente el Result; ASP.NET construirá el ObjectResult y el filtro lo manejará.
            return result;
        }

        [HttpGet("{id:guid}")]
        public async Task<IActionResult> GetUserById(Guid id, CancellationToken ct)
        {
            var result = await _sender.Send(new GetUserByIdQuery(id), ct);
            return result is null ? NotFound() : Ok(result.ToContract());
        }
    }
}