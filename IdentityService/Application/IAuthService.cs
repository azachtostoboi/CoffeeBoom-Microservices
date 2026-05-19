namespace IdentityService.Application;

public interface IAuthService
{
    Task<AuthServiceResult<UserResponse>> RegisterAsync(RegisterRequest request);

    Task<AuthResponse?> LoginAsync(LoginRequest request);
}
