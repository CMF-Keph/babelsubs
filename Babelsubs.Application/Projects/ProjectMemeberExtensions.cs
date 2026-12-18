using Babelsubs.Application.Domain;
using Babelsubs.Application.DTOs;
using Babelsubs.Application.Users;

namespace Babelsubs.Application.Projects;

public static class ProjectMemberExtensions
{
    public static ProjectMemberSummary ToSummary(
        this ProjectMember member)
    {
        return new ProjectMemberSummary(
            member.User.ToSummary(),
            member.Role.ToString(),
            member.JoinedAt
        );
    }
}