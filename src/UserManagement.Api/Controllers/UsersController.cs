using Microsoft.AspNetCore.Mvc;
using UserManagement.Api.Attributes;
using UserManagement.Api.Mappings;
using UserManagement.Application.Common.Mediator;
using UserManagement.Application.Exceptions;
using UserManagement.Application.Users.Commands.RegisterUser;
using UserManagement.Application.Users.Queries.GetUserById;
using UserManagement.Application.Users.Queries.GetUsers;
using UserManagement.Contracts.Users;
using UserManagement.Domain.Common;

namespace UserManagement.Api.Controllers;

/// <summary>
/// Controlador para la gestión de usuarios.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class UsersController(ISender sender) : ControllerBase
{
    private readonly ISender _sender = sender;

    /// <summary>Registra un nuevo usuario.</summary>
    [HttpPost(Name = "CreateUser")]
    [CreatedOnSuccess(nameof(GetUserById))]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<Result<Guid, ValidationError[]>>> RegisterUser(
        [FromBody] CreateUserRequest request,
        CancellationToken ct)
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

        // El filtro ResultToActionResultFilter convierte el Result en la respuesta HTTP.
        return result;
    }

    /// <summary>Obtiene un usuario por su Id.</summary>
    [HttpGet("{id:guid}", Name = "GetUserById")]
    [ProducesResponseType(typeof(UserResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetUserById(Guid id, CancellationToken ct)
    {
        var result = await _sender.Send(new GetUserByIdQuery(id), ct);
        return result is null ? NotFound() : Ok(result.ToContract());
    }

    /// <summary>Lista todos los usuarios.</summary>
    [HttpGet(Name = "GetAllUsers")]
    [ProducesResponseType(typeof(IReadOnlyCollection<UserResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyCollection<UserResponse>>> GetAll(CancellationToken ct)
    {
        var users = await _sender.Send(new GetUsersQuery(), ct);
        return Ok(users.ToResponse());
    }
}