using Application.DTOs;

namespace Application.Interfaces;

public interface IUserService
{
    Task<UserDto> RegisterUser(UserRegisterDto registerDto);
    Task<UserDto> LoginUser(UserLoginDto loginDto);
    Task<UserDto> GetUserById(Guid id);
    Task<List<UserDto>> GetAllUsers();
    Task<bool> ResetPasswordRequest(string email);
    Task<bool> ResetPassword(ResetPasswordDto resetDto);
    Task<bool> DeactivateUser(Guid userId);
    Task<bool> DeleteUser(Guid userId);
}