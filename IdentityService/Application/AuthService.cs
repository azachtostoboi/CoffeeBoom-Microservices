using IdentityService.Domain;
using IdentityService.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace IdentityService.Application;

public sealed class AuthService : IAuthService
{
    private readonly AppDbContext _context;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtTokenGenerator _jwtTokenGenerator;

    public AuthService(
        AppDbContext context,
        IPasswordHasher passwordHasher,
        IJwtTokenGenerator jwtTokenGenerator)
    {
        _context = context;
        _passwordHasher = passwordHasher;
        _jwtTokenGenerator = jwtTokenGenerator;
    }

    public async Task<AuthServiceResult<UserResponse>> RegisterAsync(RegisterRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.FullName))
        {
            return AuthServiceResult<UserResponse>.Failure("FullName is required.");
        }

        if (string.IsNullOrWhiteSpace(request.Email))
        {
            return AuthServiceResult<UserResponse>.Failure("Email is required.");
        }

        if (string.IsNullOrWhiteSpace(request.Password))
        {
            return AuthServiceResult<UserResponse>.Failure("Password is required.");
        }

        var emailExists = await _context.Users.AnyAsync(u => u.Email == request.Email);

        if (emailExists)
        {
            return AuthServiceResult<UserResponse>.Failure("User with this email already exists.");
        }

        if (request.Role != "Admin" && request.Role != "User")
        {
            return AuthServiceResult<UserResponse>.Failure("Role must be Admin or User.");
        }

        var user = new AppUser
        {
            FullName = request.FullName,
            Email = request.Email,
            PasswordHash = _passwordHasher.Hash(request.Password),
            Role = request.Role,
            BonusPoints = 0
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        return AuthServiceResult<UserResponse>.Success(ToUserResponse(user));
    }

    public async Task<AuthResponse?> LoginAsync(LoginRequest request)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == request.Email);

        if (user == null || !_passwordHasher.Verify(request.Password, user.PasswordHash))
        {
            return null;
        }

        return new AuthResponse
        {
            Token = _jwtTokenGenerator.GenerateToken(user),
            Email = user.Email,
            Role = user.Role,
            BonusPoints = user.BonusPoints
        };
    }

    private static UserResponse ToUserResponse(AppUser user)
    {
        return new UserResponse
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            Role = user.Role,
            BonusPoints = user.BonusPoints
        };
    }
}
