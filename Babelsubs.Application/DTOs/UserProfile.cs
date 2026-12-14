namespace Babelsubs.Application.DTOs;

public record UserProfile(Guid Id, string? DisplayName, DateTime CreatedAt);