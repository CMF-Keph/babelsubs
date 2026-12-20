using Babelsubs.Application.Domain;
using Babelsubs.Application.DTOs;
using Babelsubs.Application.Users;

namespace Babelsubs.Application.Projects;

public static class ProjectMemberExtensions
{
    public static ProjectMemberSummary ToSummary(this ProjectMember member)
    {
        return member.ToSummary(member.User);
    }

    public static ProjectMemberSummary ToSummary(this ProjectMember member, User user)
    {
        return new ProjectMemberSummary(
            user.ToSummary(),
            member.Role.ToString(),
            member.JoinedAt
        );
    }
}
