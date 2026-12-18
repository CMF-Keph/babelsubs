using Babelsubs.Application.Domain;

namespace Babelsubs.Application.DTOs;

public record ProjectSheet(
    Guid Id,
    string Name,
    string Description,
    DateOnly? Deadline,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    UserSummary Creator,
    IReadOnlyCollection<ProjectMemberSummary> Members
);