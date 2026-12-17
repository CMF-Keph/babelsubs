using Babelsubs.Application.Domain;

namespace Babelsubs.Application.DTOs;

public record ProjectSheet(Guid id, string name, string description, DateTime deadline, DateTime createdAt, DateTime updatedAt, User creator, List<User> translators, List<User> reviewers);