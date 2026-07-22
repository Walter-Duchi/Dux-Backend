using Application.DTOs;
using Application.Interfaces;
using Infraestructure.Data;
using Infraestructure.Models;
using Microsoft.EntityFrameworkCore;
namespace Infrastructure.Services;

public class UserService : IUserService
{
    private readonly DuxContext _context;
    public UserService(DuxContext context) => _context = context;
    public async Task<UserDto> RegisterUser(UserRegisterDto registerDto)
    {
        var existingUser = await _context.Users.FirstOrDefaultAsync(u => u.Username == registerDto.Username || u.Email == registerDto.Email);
        if (existingUser != null) throw new Exception("User already exists");
        var user = new User
        {
            Username = registerDto.Username,
            Email = registerDto.Email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(registerDto.Password),
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();
        return new UserDto { Id = user.Id, Username = user.Username, Email = user.Email, IsActive = user.IsActive ?? true, CreatedAt = user.CreatedAt ?? DateTime.UtcNow };
    }
    public async Task<UserDto> LoginUser(UserLoginDto loginDto)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == loginDto.Username);
        if (user == null || !BCrypt.Net.BCrypt.Verify(loginDto.Password, user.PasswordHash)) throw new Exception("Invalid credentials");
        if (!user.IsActive.GetValueOrDefault()) throw new Exception("Account deactivated");
        return new UserDto { Id = user.Id, Username = user.Username, Email = user.Email, IsActive = user.IsActive ?? true, CreatedAt = user.CreatedAt ?? DateTime.UtcNow };
    }
    public async Task<UserDto> GetUserById(Guid id)
    {
        var user = await _context.Users.FindAsync(id);
        if (user == null) throw new Exception("User not found");
        return new UserDto { Id = user.Id, Username = user.Username, Email = user.Email, IsActive = user.IsActive ?? true, CreatedAt = user.CreatedAt ?? DateTime.UtcNow };
    }
    public async Task<bool> ResetPasswordRequest(string email)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == email);
        if (user == null) return false;
        var token = Guid.NewGuid().ToString();
        user.PasswordResetToken = token;
        user.ResetTokenExpires = DateTime.UtcNow.AddHours(1);
        await _context.SaveChangesAsync();
        return true;
    }
    public async Task<bool> ResetPassword(ResetPasswordDto resetDto)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == resetDto.Email && u.PasswordResetToken == resetDto.Token && u.ResetTokenExpires > DateTime.UtcNow);
        if (user == null) return false;
        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(resetDto.NewPassword);
        user.PasswordResetToken = null;
        user.ResetTokenExpires = null;
        user.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();
        return true;
    }
    public async Task<bool> DeactivateUser(Guid userId)
    {
        var user = await _context.Users.FindAsync(userId);
        if (user == null) return false;
        user.IsActive = false;
        user.DeactivatedAt = DateTime.UtcNow;
        user.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();
        return true;
    }
    public async Task<bool> DeleteUser(Guid userId)
    {
        var user = await _context.Users.FindAsync(userId);
        if (user == null) return false;
        _context.Users.Remove(user);
        await _context.SaveChangesAsync();
        return true;
    }
    public async Task<List<UserDto>> GetAllUsers()
    {
        return await _context.Users.Where(u => u.IsActive == true).Select(u => new UserDto { Id = u.Id, Username = u.Username, Email = u.Email, IsActive = u.IsActive ?? true, CreatedAt = u.CreatedAt ?? DateTime.UtcNow }).ToListAsync();
    }
}