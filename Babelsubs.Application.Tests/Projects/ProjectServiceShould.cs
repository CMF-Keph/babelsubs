using Babelsubs.Application.Auth;
using Babelsubs.Application.Domain;
using Babelsubs.Application.DTOs;
using Babelsubs.Application.Projects;
using Babelsubs.Application.Repositories;
using Babelsubs.Application.Users;
using NSubstitute;
using Xunit;

namespace Babelsubs.Application.Tests.Projects;

public class ProjectServiceShould
{
    private readonly ICurrentAppUser currentAppUser = Substitute.For<ICurrentAppUser>();
    private readonly IProjectRepository repository = Substitute.For<IProjectRepository>();
    private readonly IUserRepository userRepository = Substitute.For<IUserRepository>();
    private readonly ProjectService service;
    private readonly NewProject input = new()
    {
        Name = "Episode 1",
        Description = "English subtitles",
        Deadline = new DateOnly(2027, 1, 31)
    };

    public ProjectServiceShould()
    {
        service = new ProjectService(currentAppUser, repository, userRepository);
    }

    [Fact]
    public async Task CreateAProjectForTheInternalUserIdAndReturnItsSheet()
    {
        var user = new User(Guid.NewGuid(), Guid.NewGuid(), "Creator");
        currentAppUser.Get().Returns(user);
        Project? savedProject = null;
        repository.Create(Arg.Do<Project>(project => savedProject = project)).Returns(Task.CompletedTask);
        repository.Get(Arg.Any<Guid>()).Returns(call =>
        {
            var project = Assert.IsType<Project>(savedProject);
            Assert.Equal(project.Id, call.Arg<Guid>());

            // Populate the same navigation properties that EF loads.
            typeof(Project).GetProperty(nameof(Project.Creator))!.SetValue(project, user);
            typeof(ProjectMember).GetProperty(nameof(ProjectMember.User))!
                .SetValue(Assert.Single(project.Members), user);
            return project;
        });

        var result = await service.Create(input);

        var project = Assert.IsType<Project>(savedProject);
        var sheet = result.Match(value => value, error => throw new InvalidOperationException(error.Code));
        var expectedUser = new UserSummary(user.Id, "Creator");
        Assert.Equal(user.Id, project.CreatorId);
        Assert.Equal(project.Id, sheet.Id);
        Assert.Equal(input.Name, sheet.Name);
        Assert.Equal(input.Description, sheet.Description);
        Assert.Equal(input.Deadline, sheet.Deadline);
        Assert.Equal(project.CreatedAt, sheet.CreatedAt);
        Assert.Equal(project.UpdatedAt, sheet.UpdatedAt);
        Assert.Equal(expectedUser, sheet.Creator);
        Assert.Equal(
            new ProjectMemberSummary(expectedUser, "Owner", Assert.Single(project.Members).JoinedAt),
            Assert.Single(sheet.Members));
    }

    [Fact]
    public async Task ReturnAccountUnavailableWithoutSavingWhenTheCurrentUserIsMissing()
    {
        currentAppUser.Get().Returns((User?)null);

        var result = await service.Create(input);

        var error = result.Match(_ => throw new InvalidOperationException("Expected an error."), error => error);
        Assert.Equal(UserErrors.AccountUnavailable, error);
        await repository.DidNotReceive().Create(Arg.Any<Project>());
    }

    [Fact]
    public async Task ReturnNotFoundWhenTheSavedProjectCannotBeReloaded()
    {
        currentAppUser.Get().Returns(new User(Guid.NewGuid(), Guid.NewGuid(), "Creator"));
        repository.Get(Arg.Any<Guid>()).Returns((Project?)null);

        var result = await service.Create(input);

        var error = result.Match(_ => throw new InvalidOperationException("Expected an error."), error => error);
        Assert.Equal(ProjectErrors.NotFound, error);
        await repository.Received(1).Create(Arg.Any<Project>());
    }

    [Fact]
    public async Task PropagateAnUnexpectedPersistenceFailure()
    {
        currentAppUser.Get().Returns(new User(Guid.NewGuid(), Guid.NewGuid(), "Creator"));
        var failure = new InvalidOperationException("Failed to persist the project.");
        repository.Create(Arg.Any<Project>()).Returns(Task.FromException(failure));

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => service.Create(input));

        Assert.Same(failure, error);
        await repository.DidNotReceive().Get(Arg.Any<Guid>());
    }

    [Fact]
    public async Task ListProjectsUsingTheCurrentInternalUserId()
    {
        var user = new User(Guid.NewGuid(), Guid.NewGuid(), "Translator");
        currentAppUser.Get().Returns(user);
        using var cancellation = new CancellationTokenSource();
        IReadOnlyList<ProjectSummary> expected =
        [
            new(Guid.NewGuid(), "Episode 1", null, DateTime.UtcNow, "Translator")
        ];
        repository.GetByMember(user.Id, cancellation.Token).Returns(expected);

        var result = await service.GetForCurrentUser(cancellation.Token);

        var projects = result.Match(value => value, error => throw new InvalidOperationException(error.Code));
        Assert.Same(expected, projects);
    }

    [Fact]
    public async Task ReturnAccountUnavailableWithoutListingProjectsWhenTheCurrentUserIsMissing()
    {
        currentAppUser.Get().Returns((User?)null);

        var result = await service.GetForCurrentUser(CancellationToken.None);

        var error = result.Match(_ => throw new InvalidOperationException("Expected an error."), error => error);
        Assert.Equal(UserErrors.AccountUnavailable, error);
        await repository.DidNotReceive().GetByMember(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ReturnNotFoundWhenNoProjectIsVisibleToTheCurrentUser()
    {
        var id = Guid.NewGuid();
        var user = new User(Guid.NewGuid(), Guid.NewGuid(), "Member");
        currentAppUser.Get().Returns(user);
        using var cancellation = new CancellationTokenSource();
        repository.GetForMember(id, user.Id, cancellation.Token).Returns((Project?)null);

        var result = await service.Get(id, cancellation.Token);

        var error = result.Match(_ => throw new InvalidOperationException("Expected an error."), error => error);
        Assert.Equal(ProjectErrors.NotFound, error);
        await repository.Received(1).GetForMember(id, user.Id, cancellation.Token);
    }

    [Fact]
    public async Task ReturnAccountUnavailableWithoutReadingProjectDetailsWhenTheCurrentUserIsMissing()
    {
        currentAppUser.Get().Returns((User?)null);

        var result = await service.Get(Guid.NewGuid(), CancellationToken.None);

        var error = result.Match(_ => throw new InvalidOperationException("Expected an error."), error => error);
        Assert.Equal(UserErrors.AccountUnavailable, error);
        await repository.DidNotReceive().GetForMember(Arg.Any<Guid>(), Arg.Any<Guid>(), Arg.Any<CancellationToken>());
        await repository.DidNotReceive().Get(Arg.Any<Guid>());
    }

    [Fact]
    public async Task RejectANonOwnerBeforeLookingUpTheUserToAdd()
    {
        var actor = new User(Guid.NewGuid(), Guid.NewGuid(), "Translator");
        var project = new Project("Episode 1", "English subtitles", null, Guid.NewGuid());
        project.AddMember(actor.Id, ProjectRole.Translator);
        currentAppUser.Get().Returns(actor);
        repository.GetForMember(project.Id, actor.Id, CancellationToken.None).Returns(project);

        var result = await service.AddMember(project.Id, new AddProjectMember
        {
            UserId = Guid.NewGuid(),
            Role = "Reviewer"
        }, CancellationToken.None);

        var error = result.Match(_ => throw new InvalidOperationException("Expected an error."), error => error);
        Assert.Equal(ProjectErrors.OwnerRequired, error);
        await userRepository.DidNotReceive().GetById(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
        await repository.DidNotReceive().TryAddMember(Arg.Any<ProjectMember>(), Arg.Any<CancellationToken>());
    }
}
