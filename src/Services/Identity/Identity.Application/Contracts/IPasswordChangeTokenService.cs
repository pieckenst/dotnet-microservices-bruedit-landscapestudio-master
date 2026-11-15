namespace Identity.Application.Contracts;

public sealed record GeneratedPasswordChangeToken(string Token, DateTime ExpiresAtUtc);

public interface IPasswordChangeTokenService
{
    GeneratedPasswordChangeToken Generate(Guid userId, DateTime nowUtc);
    Guid Validate(string token, DateTime nowUtc);
}
