using Babelsubs.Application.Auth;
using Babelsubs.Application.Domain;
using Babelsubs.Application.DTOs;
using Babelsubs.Application.Repositories;
using Babelsubs.Application.Users;
using NSubstitute;
using Xunit;

namespace Babelsubs.Application.Tests.Users;

public class UserServiceShould
{
    private readonly IUserRepository repository = Substitute.For<IUserRepository>();
    private readonly ICurrentUser currentUser = Substitute.For<ICurrentUser>();
    private readonly UserService service;

    public UserServiceShould()
    {
        currentUser.TenantId.Returns(Guid.NewGuid());
        currentUser.ObjectId.Returns(Guid.NewGuid());
        currentUser.DisplayName.Returns("Name from Entra");
        service = new UserService(repository, currentUser);
    }

    [Fact]
    public async Task ReturnTheExistingProfileWhenEnsuringAUser()
    {
        var existing = new User(currentUser.ObjectId, currentUser.TenantId, "Stored name");
        repository.GetByIdentity(currentUser.TenantId, currentUser.ObjectId).Returns(existing);

        var result = await service.EnsureCurrentUser();

        var profile = result.Match(value => value, error => throw new InvalidOperationException(error.Code));
        Assert.Equal(new UserProfile(existing.Id, "Stored name", existing.CreatedAt), profile);
        await repository.DidNotReceive().GetOrCreate(Arg.Any<User>());
    }

    [Fact]
    public async Task ProvisionAMissingUserAndReturnTheProfileThatWasPersisted()
    {
        var persisted = new User(currentUser.ObjectId, currentUser.TenantId, "Persisted name");
        repository.GetByIdentity(currentUser.TenantId, currentUser.ObjectId).Returns((User?)null);
        repository.GetOrCreate(Arg.Any<User>()).Returns(persisted);

        var result = await service.EnsureCurrentUser();

        var profile = result.Match(value => value, error => throw new InvalidOperationException(error.Code));
        Assert.Equal(new UserProfile(persisted.Id, "Persisted name", persisted.CreatedAt), profile);
        await repository.Received(1).GetOrCreate(Arg.Is<User>(user =>
            user.TenantId == currentUser.TenantId &&
            user.ObjectId == currentUser.ObjectId &&
            user.DisplayName == currentUser.DisplayName &&
            user.Id != user.ObjectId &&
            user.IsActive));
    }

    [Fact]
    public async Task ReturnTheProfileWhenReadingAnActiveUser()
    {
        var existing = new User(currentUser.ObjectId, currentUser.TenantId, null);
        repository.GetByIdentity(currentUser.TenantId, currentUser.ObjectId).Returns(existing);

        var result = await service.GetCurrentUser();

        var profile = result.Match(value => value, error => throw new InvalidOperationException(error.Code));
        Assert.Equal(new UserProfile(existing.Id, null, existing.CreatedAt), profile);
    }

    [Fact]
    public async Task ReturnNotFoundWithoutProvisioningWhenReadingAMissingUser()
    {
        repository.GetByIdentity(currentUser.TenantId, currentUser.ObjectId).Returns((User?)null);

        var result = await service.GetCurrentUser();

        var error = result.Match(_ => throw new InvalidOperationException("Expected an error."), error => error);
        Assert.Equal(UserErrors.NotFound, error);
        await repository.DidNotReceive().GetOrCreate(Arg.Any<User>());
    }

    [Fact]
    public async Task ReturnAccountUnavailableWhenReadingAnInactiveUser()
    {
        var inactive = new User(currentUser.ObjectId, currentUser.TenantId, "Inactive user");
        typeof(User).GetProperty(nameof(User.IsActive))!.SetValue(inactive, false);
        repository.GetByIdentity(currentUser.TenantId, currentUser.ObjectId).Returns(inactive);

        var result = await service.GetCurrentUser();

        var error = result.Match(_ => throw new InvalidOperationException("Expected an error."), error => error);
        Assert.Equal(UserErrors.AccountUnavailable, error);
        await repository.DidNotReceive().GetOrCreate(Arg.Any<User>());
    }
}
