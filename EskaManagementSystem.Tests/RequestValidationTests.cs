using System.ComponentModel.DataAnnotations;
using EskaManagementSystem.Entities.DTOs.Auth;
using EskaManagementSystem.Entities.DTOs.Group;
using EskaManagementSystem.Entities.DTOs.User;
using Xunit;

namespace EskaManagementSystem.Tests;

public class RequestValidationTests
{
    [Fact]
    public void LoginRequest_RejectsMalformedEmail()
    {
        var request = new LoginRequestDto { Email = "not-an-email", Password = "ValidPass123" };

        var errors = Validate(request);

        Assert.Contains(errors, error => error.MemberNames.Contains(nameof(request.Email)));
    }

    [Fact]
    public void ResetPasswordRequest_RejectsNonSixDigitOtp()
    {
        var request = new ResetPasswordRequestDto
        {
            Email = "user@example.com",
            Code = "12345A",
            NewPassword = "NewSecure123",
            ConfirmPassword = "NewSecure123"
        };

        var errors = Validate(request);

        Assert.Contains(errors, error => error.MemberNames.Contains(nameof(request.Code)));
    }

    [Fact]
    public void ResetPasswordRequest_RejectsMismatchedConfirmation()
    {
        var request = new ResetPasswordRequestDto
        {
            Email = "user@example.com",
            Code = "123456",
            NewPassword = "NewSecure123",
            ConfirmPassword = "Different123"
        };

        var errors = Validate(request);

        Assert.Contains(errors, error => error.MemberNames.Contains(nameof(request.ConfirmPassword)));
    }

    [Fact]
    public void CreateGroupRequest_RejectsNonPositiveCompanyId()
    {
        var request = new CreateGroupRequestDto
        {
            Name = "Support",
            Description = "",
            CompanyId = 0
        };

        var errors = Validate(request);

        Assert.Contains(errors, error => error.MemberNames.Contains(nameof(request.CompanyId)));
    }

    [Fact]
    public void CreateUserRequest_AllowsNullCompanyIdAtDtoLevel()
    {
        var request = new CreateUserRequestDto
        {
            Name = "ESKA User",
            Email = "eska@example.com",
            Password = "ValidPass123",
            IsAdmin = true,
            SystemUser = false,
            CompanyId = null
        };

        var errors = Validate(request);

        Assert.Empty(errors);
    }

    private static List<ValidationResult> Validate(object instance)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(instance, new ValidationContext(instance), results, validateAllProperties: true);
        return results;
    }
}
