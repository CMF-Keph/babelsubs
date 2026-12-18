namespace Babelsubs.Application.DTOs;

public record UserSummary(
    Guid Id,
    string? DisplayName
);