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

        var bankDetails = await GetBankDetailsAsync(user, ct);

        return new UserProfileDto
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
        if (user.UserRole == UserRole.Instructor)
        {
            var instructor = await _unitOfWork.Repository<Instructor>()
                .FirstOrDefaultAsync(i => i.UserID == userId, ct);
            if (instructor is null)
                throw new NotFoundException(nameof(Instructor), userId);

            instructor.FullName = user.FullName;
            instructor.PhoneNumber = user.PhoneNumber;
            instructor.Headline = user.Headline;
            instructor.Bio = user.Bio;
            instructor.ProfileImage = user.ProfileImage;
            instructor.BankDetails = request.BankDetails?.Trim() ?? string.Empty;
            _unitOfWork.Repository<Instructor>().Update(instructor);
            bankDetails = instructor.BankDetails;
        }
        else
        {
            _unitOfWork.Repository<User>().Update(user);
        }

        await _unitOfWork.SaveChangesAsync(ct);

        return new UserProfileDto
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

    private async Task<string?> GetBankDetailsAsync(User user, CancellationToken ct)
    {
        if (user.UserRole != UserRole.Instructor)
            return null;

        var instructor = await _unitOfWork.Repository<Instructor>()
            .FirstOrDefaultAsync(i => i.UserID == user.UserID, ct);
        return instructor?.BankDetails;
    }
}
