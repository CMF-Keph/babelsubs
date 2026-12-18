using Babelsubs.Application.Domain;
using Babelsubs.Application.DTOs;
using Babelsubs.Application.Users;

namespace Babelsubs.Application.Projects;

public static class ProjectExtensions
{
    public static ProjectSheet ToSheet(this Project project)
    {
        return new ProjectSheet(
            project.Id,
            project.Name,
            project.Description,
            project.Deadline,
            project.CreatedAt,
            project.UpdatedAt,
            project.Creator.ToSummary(),
            project.Members
                .Select(member => member.ToSummary())
                .ToList()
        );
    }
}