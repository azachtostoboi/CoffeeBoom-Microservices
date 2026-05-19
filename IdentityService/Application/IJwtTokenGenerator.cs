using IdentityService.Domain;

namespace IdentityService.Application;

public interface IJwtTokenGenerator
{
    string GenerateToken(AppUser user);
}
