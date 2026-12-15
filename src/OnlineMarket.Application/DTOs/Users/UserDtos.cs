namespace OnlineMarket.Application.DTOs.Users;

public record UserProfileDto(
    Guid Id,
    string Email,
    string FirstName,
    string LastName,
    string? PhoneNumber,
    string? AvatarUrl,
    string Role
);

public record UpdateProfileDto(string FirstName, string LastName, string? PhoneNumber);

public record AdminUserDto(
    Guid Id,
    string Email,
    string FirstName,
    string LastName,
    string? PhoneNumber,
    string Role,
    bool EmailConfirmed,
    DateTime CreatedAt,
    int OrderCount
);

public record UpdateUserRoleDto(string Role);

public record AddressDto(
    Guid Id,
    string FullName,
    string PhoneNumber,
    string Country,
    string City,
    string? District,
    string? Neighborhood,
    string Street,
    string? Building,
    string? Apartment,
    string? PostalCode,
    double? Latitude,
    double? Longitude,
    bool IsDefault
);

public record CreateAddressDto(
    string FullName,
    string PhoneNumber,
    string Country,
    string City,
    string? District,
    string? Neighborhood,
    string Street,
    string? Building,
    string? Apartment,
    string? PostalCode,
    double? Latitude,
    double? Longitude,
    bool IsDefault
);
