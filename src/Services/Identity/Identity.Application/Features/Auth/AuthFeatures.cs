using FluentValidation;
using Identity.Application.Contracts;
using Identity.Application.DTOs;
using Identity.Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace Identity.Application.Features.Auth;

public sealed record LoginCommand(string UserName, string Password) : IRequest<AuthResponse>;

public sealed class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(request => request.UserName).NotEmpty().MaximumLength(80);
        RuleFor(request => request.Password).NotEmpty().MaximumLength(256);
    }
}

public sealed class LoginCommandHandler(
    IIdentityRepository repository,
    IPasswordHasher<UserCredential> passwordHasher,
    IJwtTokenGenerator tokenGenerator,
    IPasswordChangeTokenService passwordChangeTokenService) : IRequestHandler<LoginCommand, AuthResponse>
{
    public async Task<AuthResponse> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var user = await repository.FindByNormalizedUserNameAsync(request.UserName.Trim().ToUpperInvariant(), cancellationToken);
        var now = DateTime.UtcNow;
        if (user is null || !user.IsActive || user.Role is null || !user.Role.IsActive || user.IsLockedOut(now))
            throw new UnauthorizedAccessException("Invalid username or password.");

        var verification = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        if (verification == PasswordVerificationResult.Failed)
        {
            user.RegisterFailedLogin(now);
            await repository.UpdateUserAsync(user, cancellationToken);
            throw new UnauthorizedAccessException("Invalid username or password.");
        }
        if (verification == PasswordVerificationResult.SuccessRehashNeeded)
            user.SetPasswordHash(passwordHasher.HashPassword(user, request.Password), now);
        user.RegisterSuccessfulLogin(now);
        await repository.UpdateUserAsync(user, cancellationToken);

        if (user.RequiresPasswordChange)
        {
            var passwordChangeToken = passwordChangeTokenService.Generate(user.Id, now);
            return new AuthResponse(null, "PasswordChange", passwordChangeToken.ExpiresAtUtc, true,
                passwordChangeToken.Token, IdentityUserDto.From(user));
        }

        var token = tokenGenerator.Generate(user, now);
        return new AuthResponse(token.AccessToken, "Bearer", token.ExpiresAtUtc, false, null, IdentityUserDto.From(user));
    }
}

public sealed record ChangePasswordCommand(string Token, string NewPassword, string ConfirmPassword) : IRequest<IdentityUserDto>;

public sealed class ChangePasswordCommandValidator : AbstractValidator<ChangePasswordCommand>
{
    public ChangePasswordCommandValidator()
    {
        RuleFor(request => request.Token).NotEmpty();
        RuleFor(request => request.NewPassword).NotEmpty().MinimumLength(12).MaximumLength(256)
            .NotEqual("admin", StringComparer.OrdinalIgnoreCase)
            .WithMessage("Choose a password other than the temporary development password.");
        RuleFor(request => request.ConfirmPassword).Equal(request => request.NewPassword)
            .WithMessage("The password confirmation does not match.");
    }
}

public sealed class ChangePasswordCommandHandler(
    IIdentityRepository repository,
    IPasswordHasher<UserCredential> passwordHasher,
    IPasswordChangeTokenService passwordChangeTokenService) : IRequestHandler<ChangePasswordCommand, IdentityUserDto>
{
    public async Task<IdentityUserDto> Handle(ChangePasswordCommand request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var now = DateTime.UtcNow;
        var userId = passwordChangeTokenService.Validate(request.Token, now);
        var user = await repository.GetUserByIdAsync(userId, cancellationToken);
        if (user is null || !user.IsActive || !user.RequiresPasswordChange)
            throw new UnauthorizedAccessException("The password-change request is invalid or has already been used.");

        user.SetPasswordHash(passwordHasher.HashPassword(user, request.NewPassword), now);
        await repository.UpdateUserAsync(user, cancellationToken);
        return IdentityUserDto.From(user);
    }
}
