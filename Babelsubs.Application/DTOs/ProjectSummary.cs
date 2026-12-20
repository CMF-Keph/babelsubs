namespace Babelsubs.Application.DTOs;

public record ProjectSummary(
    Guid Id,
    string Name,
    DateOnly? Deadline,
    DateTime UpdatedAt,
    string Role
);
