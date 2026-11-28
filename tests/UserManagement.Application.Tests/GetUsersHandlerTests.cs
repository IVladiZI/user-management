using FluentAssertions;
using Moq;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UserManagement.Application.Users.Queries.GetUsers;
using UserManagement.Domain;
using UserManagement.Domain.Entities;
using UserManagement.Domain.Repositories;
using Xunit;

namespace UserManagement.Application.Tests;

public class GetUsersHandlerTests
{
    private readonly Mock<IUserRepository> _repo = new();

    [Fact]
    public async Task Handle_Should_Return_Empty_List_When_No_Users()
    {
        // Arrange
        _repo.Setup(r =>
                r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        var handler = new GetUsersHandler(_repo.Object);

        // Act
        var result = await handler.Handle(
            new GetUsersQuery(),
            CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Should().BeEmpty();

        _repo.Verify(r =>
            r.GetAllAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_Should_Return_All_Users()
    {
        // Arrange
        var users =
            new List<User>
            {
                CreateUser(
                    "Vladimir",
                    "Chacolla",
                    "Condori",
                    "12345678",
                    "vladimir@test.com"),

                CreateUser(
                    "Juan",
                    "Perez",
                    "Suarez",
                    "87654321",
                    "juan@test.com")
            };

        _repo.Setup(r =>
                r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(users);

        var handler = new GetUsersHandler(_repo.Object);

        // Act
        var result = await handler.Handle(
            new GetUsersQuery(),
            CancellationToken.None);

        // Assert
        result.Should().HaveCount(2);

        result.Should().Contain(user =>
            user.FirstName == "Vladimir" &&
            user.Email == "vladimir@test.com");

        result.Should().Contain(user =>
            user.FirstName == "Juan" &&
            user.Email == "juan@test.com");

        _repo.Verify(r =>
            r.GetAllAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }

    private static User CreateUser(string firstName,string lastName,string secondLastName,string documentNumber,string email)
    {
        var result = User.TryCreate(
            firstName, lastName, secondLastName,
            new Document(documentNumber),
            new Email(email),
            new DateOnly(1990, 1, 1));

        result.IsSuccess.Should().BeTrue("El usuario de prueba debería ser válido");

        return result.Value!;
    }
}