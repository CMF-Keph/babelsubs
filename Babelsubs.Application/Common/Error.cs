namespace Babelsubs.Application.Common;

public record Error(string Code, string Message, ErrorType Type);