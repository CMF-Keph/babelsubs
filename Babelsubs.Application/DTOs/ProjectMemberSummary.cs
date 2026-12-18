namespace Babelsubs.Application.DTOs;

public record ProjectMemberSummary(
    UserSummary User,
    string Role,
    DateTime JoinedAt
);