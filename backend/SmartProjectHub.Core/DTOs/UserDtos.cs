using SmartProjectHub.Core.Enums;

namespace SmartProjectHub.Core.DTOs;

public record UserDto(
    Guid Id,
    string FirstName,
    string LastName,
    string FullName,
    string Email,
    string Role,
    string Department,
    bool IsActive);

public record CreateUserDto(
    string FirstName,
    string LastName,
    string Email,
    UserRole Role,
    string Department);

public record UpdateUserDto(
    string FirstName,
    string LastName,
    string Email,
    UserRole Role,
    string Department,
    bool IsActive);
