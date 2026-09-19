using FluentAssertions;
using System;
using UserManagement.Domain.Errors;
using Xunit;

namespace UserManagement.Domain.Tests;

public class UserTests
{
    [Fact]
    public void TryCreate_Should_Return_Fail_When_Underage()
    {
        var birth = new DateOnly(DateTime.UtcNow.Year - 17, 1, 1);

        var result = User.TryCreate(
            new FullName("John", "Doe", "Smith"),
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
            new FullName("John", "Doe", "Smith"),
            new Document("DOC-1"),
            new Email("john@doe.com"),
            birth);

        result.IsSuccess.Should().BeTrue();
        var user = result.Value!;
        user.Id.Should().NotBe(Guid.Empty);
        user.FullName.Name.Should().Be("John");
        user.Document.NumberDocument.Should().Be("DOC-1");
        user.Email.Value.Should().Be("john@doe.com");
    }
}