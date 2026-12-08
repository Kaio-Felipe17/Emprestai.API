using AutoMapper;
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

    [Fact]
    public async Task Handle_ShouldThrow_WhenContactDataIsDuplicated()
    {
        // Arrange
        _personRepositoryMock
            .Setup(repo => repo.ExistsByEmailOrPhoneAsync(
                "ana@email.com",
                null,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var command = new CreatePersonCommand
        {
            Name = "Ana",
            Email = "ana@email.com",
            Phone = null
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
}
