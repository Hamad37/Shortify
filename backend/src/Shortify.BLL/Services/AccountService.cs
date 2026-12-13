using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Shortify.BLL.DTOs;

namespace Shortify.BLL.Services;

public sealed class AccountService(UserManager<IdentityUser> users, SignInManager<IdentityUser> sessions)
{
    public async Task<AccountResponse> RegisterAsync(Credentials request)
    {
        var email = request.Email.Trim();
        var user = new IdentityUser { UserName = email, Email = email };
        var result = await users.CreateAsync(user, request.Password);
        if (!result.Succeeded)
        {
            if (result.Errors.Any(error => error.Code.StartsWith("Password", StringComparison.Ordinal)))
                throw new ValidationException("Use at least 12 characters with uppercase, lowercase, a digit and a symbol.");

            throw new ValidationException("Unable to register this email. Check the address or try signing in.");
        }

        await sessions.SignInAsync(user, isPersistent: false);
        return new AccountResponse(email);
    }

    public async Task<AccountResponse?> LoginAsync(Credentials request)
    {
        var user = await users.FindByNameAsync(request.Email.Trim());
        if (user == null) return null;

        var result = await sessions.PasswordSignInAsync(user, request.Password,
            isPersistent: false, lockoutOnFailure: true);
        return result.Succeeded ? new AccountResponse(user.Email!) : null;
    }

    public Task LogoutAsync() => sessions.SignOutAsync();
}
