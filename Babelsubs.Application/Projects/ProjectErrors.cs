using Babelsubs.Application.Common;

namespace Babelsubs.Application.Projects;

public static class ProjectErrors
{
    public static readonly Error NotFound = new(
        "Project.NotFound",
        "The project was not found.",
        ErrorType.NotFound
    );

    public static readonly Error OwnerRequired = new(
        "Project.OwnerRequired",
        "Only a project owner can perform this action.",
        ErrorType.Forbidden
    );

    public static readonly Error MemberRoleNotAllowed = new(
        "Project.MemberRoleNotAllowed",
        "A new member must be a Translator or Reviewer.",
        ErrorType.Validation
    );

    public static readonly Error MemberAlreadyExists = new(
        "Project.MemberAlreadyExists",
        "This user is already a member of the project.",
        ErrorType.Conflict
    );

    public static readonly Error MemberNotFound = new(
        "Project.MemberNotFound",
        "The project membership was not found.",
        ErrorType.NotFound
    );

    public static readonly Error MemberRoleNotRemovable = new(
        "Project.MemberRoleNotRemovable",
        "Only Translator or Reviewer memberships can be removed.",
        ErrorType.Conflict
    );
}
