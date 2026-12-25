using AutoMapper;
using Castle.Core.Configuration;
using Emprestai.Application.Exceptions;
using Emprestai.Application.Mappings;
using Emprestai.Application.Persons.Create;
using Emprestai.Application.Repositories;
using Emprestai.Domain.Entities;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace Emprestai.Tests.Application;

public class CreatePersonHandlerTests
{
    private readonly Mock<IPersonRepository> _personRepositoryMock;

	public CreatePersonHandlerTests()
	{
        _personRepositoryMock = new Mock<IPersonRepository>();
    }

    [Theory]
    [InlineData("ana@email.com", null)]
    [InlineData(null, "11987654321")]
    public async Task Handle_ShouldThrow_WhenContactDataIsDuplicated(string? email, string? phone)
    {
        // Arrange
        _personRepositoryMock
            .Setup(repo => repo.ExistsByEmailOrPhoneAsync(
                email,
                phone,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var command = new CreatePersonCommand
        {
            Name = "Ana",
            Email = email,
            Phone = phone
        };

        var configuration = new MapperConfiguration(
            cfg => cfg.AddProfile<PersonMappingProfile>(),
            NullLoggerFactory.Instance);

        var mapper = configuration.CreateMapper();
        var handler = new CreatePersonHandler(_personRepositoryMock.Object, mapper);

        // Act && Assert
        await Assert.ThrowsAsync<DuplicateDataException>(
            () => handler.Handle(command, CancellationToken.None));

        _personRepositoryMock.Verify(
            repo => repo.CreateAsync(
                It.IsAny<Person>(),
                It.IsAny<CancellationToken>()),
            Times.Never());
    }

    [Fact]
    public async Task Handle_ShouldCreatePerson_WhenDataIsValid()
    {
        // Arrange
        var email = "ana@email.com";
        var phone = "11987654321";
        var expectedId = Guid.NewGuid();

        _personRepositoryMock
            .Setup(repo => repo.ExistsByEmailOrPhoneAsync(
                email,
                phone,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var command = new CreatePersonCommand
        {
            Name = "Ana",
            Email = email,
            Phone = phone
        };

        var configuration = new MapperConfiguration(
            cfg => cfg.AddProfile<PersonMappingProfile>(),
            NullLoggerFactory.Instance);

        var mapper = configuration.CreateMapper();
        var handler = new CreatePersonHandler(_personRepositoryMock.Object, mapper);

        _personRepositoryMock
           .Setup(repo => repo.CreateAsync(
               It.IsAny<Person>(),
               It.IsAny<CancellationToken>()))
           .ReturnsAsync((Person person, CancellationToken _) =>
           {
               person.Id = expectedId;
               return person;
           });

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        _personRepositoryMock.Verify(
            repo => repo.CreateAsync(
                It.IsAny<Person>(),
                It.IsAny<CancellationToken>()),
            Times.Once());

        Assert.Equal("Ana", result.Name);
        Assert.Equal("ana@email.com", result.Email);
        Assert.Equal("11987654321", result.Phone);
        Assert.Equal(expectedId, result.Id);
    }
}
