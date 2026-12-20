using Babelsubs.Application.Common;

namespace Babelsubs.Application.Projects;

public static class ProjectErrors
{
    public static readonly Error NotFound = new(
        "Project.NotFound",
        "The project was not found.",
        ErrorType.NotFound
    );
}