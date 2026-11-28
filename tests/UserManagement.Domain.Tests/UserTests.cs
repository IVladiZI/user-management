using FluentAssertions;
using System;
using UserManagement.Domain.Entities;
using UserManagement.Domain.Enums;
using UserManagement.Domain.Errors;
using Xunit;

namespace UserManagement.Domain.Tests;

public class UserTests
{
    [Fact]
    public void TryCreate_Should_Return_Fail_When_InvalidAge()
    {
        var birth = new DateOnly(DateTime.UtcNow.Year - 17, 1, 1);

        var result = User.TryCreate(
            "John", "Doe", "Smith",
            new Document("DOC-1"),
            new Email("john@doe.com"),
            birth);

        result.IsSuccess.Should().BeFalse();
        result.Error!.Code.Should().Be(BusinessErrorCode.InvalidAge);
    }

    [Fact]
    public void TryCreate_Should_Succeed_When_OfLegalAge()
    {
        var birth = new DateOnly(DateTime.UtcNow.Year - 25, 1, 1);

        var result = User.TryCreate(
            "John", "Doe", "Smith",
            new Document("DOC-1"),
            new Email("john@doe.com"),
            birth);

        result.IsSuccess.Should().BeTrue();
        var user = result.Value!;
        user.Id.Should().NotBe(Guid.Empty);
        user.FirstName.Should().Be("John");
        user.LastName.Should().Be("Doe");
        user.SecondLastName.Should().Be("Smith");
        user.Document.NumberDocument.Should().Be("DOC-1");
        user.Email.Value.Should().Be("john@doe.com");
    }

    [Fact]
    public void User_Should_Be_Active_When_Created()
    {
        var birth = new DateOnly(DateTime.UtcNow.Year - 25, 1, 1);

        var result = User.TryCreate(
            "John", "Doe", "Smith",
            new Document("DOC-1"),
            new Email("john@doe.com"),
            birth);

        var user = result.Value!;
        user.Status.Should().Be(UserStatus.Active);
    }

    [Fact]
    public void User_Should_Have_Null_UpdatedAt_When_Created()
    {
        var birth = new DateOnly(DateTime.UtcNow.Year - 25, 1, 1);

        var result = User.TryCreate(
            "John", "Doe", "Smith",
            new Document("DOC-1"),
            new Email("john@doe.com"),
            birth);

        var user = result.Value!;
        user.UpdatedAt.Should().BeNull();
    }

    [Fact]
    public void Deactivate_Should_Set_Status_To_Inactive()
    {
        var birth = new DateOnly(DateTime.UtcNow.Year - 25, 1, 1);

        var result = User.TryCreate(
            "John", "Doe", "Smith",
            new Document("DOC-1"),
            new Email("john@doe.com"),
            birth);

        var user = result.Value!;
        user.Deactivate();
        user.Status.Should().Be(UserStatus.Inactive);
    }

    [Fact]
    public void Activate_Should_Set_Status_To_Active()
    {
        var birth = new DateOnly(DateTime.UtcNow.Year - 25, 1, 1);

        var result = User.TryCreate(
            "John", "Doe", "Smith",
            new Document("DOC-1"),
            new Email("john@doe.com"),
            birth);

        var user = result.Value!;

        user.Deactivate();
        user.Activate();
        user.Status.Should().Be(UserStatus.Active);
    }
}