using FluentAssertions;
using Moq;
using System;
using System.Threading;
using System.Threading.Tasks;
using UserManagement.Application.Users.Commands.RegisterUser;
using UserManagement.Domain;
using UserManagement.Domain.Entities;
using UserManagement.Domain.Errors;
using UserManagement.Domain.Repositories;
using Xunit;

namespace UserManagement.Application.Tests;

public class RegisterUserCommandHandlerTests
{
    private readonly Mock<IUserRepository> _repo = new();
    private readonly Mock<IUnitOfWork> _uow = new();

    [Fact]
    public async Task Handle_Should_Return_Error_When_Document_Exists()
    {
        // Arrange
        var cmd = new RegisterUserCommand
        {
            Name = "John",
            LastName = "Doe",
            SecondLastName = "Smith",
            DocumentNumber = "DOC-1",
            Email = "john@doe.com",
            BirthDate = new DateOnly(DateTime.UtcNow.Year - 25, 1, 1)
        };

        _repo.Setup(r => r.ExistsByDocumentAsync(It.IsAny<Document>(), It.IsAny<CancellationToken>()))
             .ReturnsAsync(true);

        var handler = new RegisterUserCommandHandler(_repo.Object, _uow.Object);

        // Act
        var result = await handler.Handle(cmd, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Error.Should().NotBeNull();
        result.Error.Should().Contain(e =>
            e.Code == BusinessErrorCode.ExistingDocumentNumber &&
            e.Detail == "DOC-1");

        _repo.Verify(r => r.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()), Times.Never);
        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_Should_Return_Error_When_Email_Exists()
    {
        // Arrange
        var cmd = new RegisterUserCommand
        {
            Name = "John",
            LastName = "Doe",
            SecondLastName = "Smith",
            DocumentNumber = "DOC-1",
            Email = "john@doe.com",
            BirthDate = new DateOnly(DateTime.UtcNow.Year - 25, 1, 1)
        };

        _repo.Setup(r => r.ExistsByDocumentAsync(It.IsAny<Document>(), It.IsAny<CancellationToken>()))
             .ReturnsAsync(false);
        _repo.Setup(r => r.ExistsByEmailAsync(It.IsAny<Email>(), It.IsAny<CancellationToken>()))
             .ReturnsAsync(true);

        var handler = new RegisterUserCommandHandler(_repo.Object, _uow.Object);

        // Act
        var result = await handler.Handle(cmd, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Error.Should().NotBeNull();
        result.Error.Should().Contain(e =>
            e.Code == BusinessErrorCode.ExistingEmail &&
            e.Detail == "john@doe.com");

        // Verificar que no se guardó
        _repo.Verify(r => r.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()), Times.Never);
        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_Should_Create_And_Persist_User_When_Unique()
    {
        // Arrange
        var cmd = new RegisterUserCommand
        {
            Name = "John",
            LastName = "Doe",
            SecondLastName = "Smith",
            DocumentNumber = "DOC-1",
            Email = "john@doe.com",
            BirthDate = new DateOnly(DateTime.UtcNow.Year - 25, 1, 1)
        };

        _repo.Setup(r => r.ExistsByDocumentAsync(It.IsAny<Document>(), It.IsAny<CancellationToken>()))
             .ReturnsAsync(false);
        _repo.Setup(r => r.ExistsByEmailAsync(It.IsAny<Email>(), It.IsAny<CancellationToken>()))
             .ReturnsAsync(false);
        _uow.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
             .ReturnsAsync(1);

        var handler = new RegisterUserCommandHandler(_repo.Object, _uow.Object);

        // Act
        var result = await handler.Handle(cmd, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBe(Guid.Empty);
        result.Error.Should().BeNull();

        _repo.Verify(r => r.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()), Times.Once);
        _uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_Should_Return_Error_When_Invalid_Email()
    {
        // Arrange
        var cmd = new RegisterUserCommand
        {
            Name = "John",
            LastName = "Doe",
            SecondLastName = "Smith",
            DocumentNumber = "DOC-1",
            Email = "invalid-email",  // Email inválido
            BirthDate = new DateOnly(DateTime.UtcNow.Year - 25, 1, 1)
        };

        var handler = new RegisterUserCommandHandler(_repo.Object, _uow.Object);

        // Act
        var result = await handler.Handle(cmd, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Error.Should().NotBeNull();
        result.Error.Should().Contain(e => e.Code == BusinessErrorCode.InvalidEmailFormat);
    }

    [Fact]
    public async Task Handle_Should_Return_Error_When_Under_18()
    {
        // Arrange
        var cmd = new RegisterUserCommand
        {
            Name = "John",
            LastName = "Doe",
            SecondLastName = "Smith",
            DocumentNumber = "DOC-1",
            Email = "john@doe.com",
            BirthDate = new DateOnly(DateTime.UtcNow.Year - 17, 1, 1)  // 17 años
        };

        _repo.Setup(r => r.ExistsByDocumentAsync(It.IsAny<Document>(), It.IsAny<CancellationToken>()))
             .ReturnsAsync(false);
        _repo.Setup(r => r.ExistsByEmailAsync(It.IsAny<Email>(), It.IsAny<CancellationToken>()))
             .ReturnsAsync(false);

        var handler = new RegisterUserCommandHandler(_repo.Object, _uow.Object);

        // Act
        var result = await handler.Handle(cmd, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Error.Should().NotBeNull();
        result.Error.Should().Contain(e => e.Code == BusinessErrorCode.InvalidAge);
    }
}