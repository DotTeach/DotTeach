using DotTeach.Application.DTOs.Users;
using DotTeach.Application.Interfaces;
using DotTeach.Domain.Entities;
using DotTeach.Domain.Enums;
using DotTeach.Domain.Exceptions;

namespace DotTeach.Infrastructure.Services;

public class UserProfileService : IUserProfileService
{
    private readonly IUnitOfWork _unitOfWork;

    public UserProfileService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<UserProfileDto> GetProfileAsync(int userId, CancellationToken ct = default)
    {
        var user = await _unitOfWork.Repository<User>().GetByIdAsync(userId);
        if (user is null)
            throw new NotFoundException(nameof(User), userId);

        var bankDetails = user is Instructor instructor ? instructor.BankDetails : null;

        return MapToDto(user, bankDetails);
    }

    public async Task<UserProfileDto> UpdateProfileAsync(int userId, UpdateUserProfileDto request, CancellationToken ct = default)
    {
        var user = await _unitOfWork.Repository<User>().GetByIdAsync(userId);
        if (user is null)
            throw new NotFoundException(nameof(User), userId);

        user.FullName = request.FullName.Trim();
        user.PhoneNumber = request.PhoneNumber?.Trim() ?? string.Empty;
        user.Headline = request.Headline?.Trim() ?? string.Empty;
        user.Bio = request.Bio?.Trim() ?? string.Empty;
        user.ProfileImage = request.ProfileImage?.Trim() ?? string.Empty;

        string? bankDetails = null;
        if (user is Instructor instructor)
        {
            instructor.BankDetails = request.BankDetails?.Trim() ?? string.Empty;
            bankDetails = instructor.BankDetails;
        }
        else if (user.UserRole == UserRole.Instructor)
        {
            throw new NotFoundException(nameof(Instructor), userId);
        }

        _unitOfWork.Repository<User>().Update(user);
        await _unitOfWork.SaveChangesAsync(ct);

        return MapToDto(user, bankDetails);
    }

    public async Task ChangePasswordAsync(int userId, ChangePasswordDto request, CancellationToken ct = default)
    {
        var user = await _unitOfWork.Repository<User>().GetByIdAsync(userId);
        if (user is null)
            throw new NotFoundException(nameof(User), userId);

        if (!BCrypt.Net.BCrypt.Verify(request.CurrentPassword, user.PasswordHash))
            throw new UnauthorizedException("The current password is incorrect.");

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
        _unitOfWork.Repository<User>().Update(user);
        await _unitOfWork.SaveChangesAsync(ct);
    }

    private static UserProfileDto MapToDto(User user, string? bankDetails) => new()
    {
        UserID = user.UserID,
        FullName = user.FullName,
        Email = user.Email,
        PhoneNumber = user.PhoneNumber,
        Headline = user.Headline,
        Bio = user.Bio,
        ProfileImage = user.ProfileImage,
        BankDetails = bankDetails
    };
}
