using CourseReg.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using IAppPasswordHasher = CourseReg.Application.Auth.IPasswordHasher;

namespace CourseReg.Infrastructure.Auth;

public class IdentityArgon2Hasher(IAppPasswordHasher hasher) : IPasswordHasher<AppUser>
{
    public string HashPassword(AppUser user, string password) => hasher.Hash(password);

    public PasswordVerificationResult VerifyHashedPassword(AppUser user, string hashedPassword, string providedPassword)
        => hasher.Verify(providedPassword, hashedPassword)
            ? PasswordVerificationResult.Success
            : PasswordVerificationResult.Failed;
}
