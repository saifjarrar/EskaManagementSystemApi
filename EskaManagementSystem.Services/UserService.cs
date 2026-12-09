
using EskaManagementSystem.Data;
using EskaManagementSystem.Entities.DTOs.User;
using EskaManagementSystem.Models;
using EskaManagementSystem.Services.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EskaManagementSystem.Services;

public class UserService : IUserService
{
    private readonly AppDBContext _context;
    private readonly IPasswordHasher<User> _passwordHasher;

    public UserService(
        AppDBContext context,
        IPasswordHasher<User> passwordHasher)
    {
        _context = context;
        _passwordHasher = passwordHasher;
    }

    public async Task<UserResponseDto> CreateUserAsync(
        CreateUserRequestDto request,
        int? allowedCompanyId = null)
    {
        // Admin can only create Normal users inside their own company.
        if (allowedCompanyId.HasValue)
        {
            if (request.IsAdmin || !request.SystemUser)
            {
                throw new UnauthorizedAccessException(
                    "Admins can only create Normal users.");
            }

            request.CompanyId = allowedCompanyId.Value;
        }

        var email = request.Email.Trim().ToLowerInvariant();
        var name = request.Name.Trim();

        ValidateRole(request.IsAdmin, request.SystemUser);

        if (await _context.Users.AnyAsync(user =>
            user.CompanyId == request.CompanyId && user.Name == name))
        {
            throw new InvalidOperationException(
                "A user with this name already exists in the selected company.");
        }

        if (await _context.Users.AnyAsync(user => user.Email == email))
        {
            throw new InvalidOperationException(
                "A user with this email already exists.");
        }

        await EnsureCompanyExistsAsync(
            request.CompanyId,
            request.IsAdmin,
            request.SystemUser);

        var user = new User
        {
            Name = name,
            Email = email,
            PhoneNumber = request.PhoneNumber?.Trim(),
            IsAdmin = request.IsAdmin,
            SystemUser = request.SystemUser,
            CompanyId = request.CompanyId,
            IsActive = true,
            PasswordExpiryDate = DateTime.UtcNow.AddMonths(2)
        };

        user.PasswordHash = _passwordHasher.HashPassword(
            user,
            request.Password);

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        return await GetRequiredUserResponseAsync(user.Id);
    }

    public async Task<List<UserResponseDto>> GetUsersAsync(
        string? search,
        int? companyId,
        int? allowedCompanyId = null)
    {
        var query = _context.Users
            .AsNoTracking()
            .Include(user => user.Company)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var searchTerm = search.Trim();

            query = query.Where(user =>
                user.Name.Contains(searchTerm) ||
                user.Email.Contains(searchTerm));
        }

        // The allowed company always overrides the requested company.
        var effectiveCompanyId = allowedCompanyId ?? companyId;

        if (effectiveCompanyId.HasValue)
        {
            query = query.Where(user =>
                user.CompanyId == effectiveCompanyId.Value);
        }

        if (allowedCompanyId.HasValue)
        {
            query = query.Where(user =>
                !user.IsAdmin && user.SystemUser);
        }

        var users = await query
            .OrderBy(user => user.Name)
            .ToListAsync();

        return users.Select(MapToResponse).ToList();
    }

    public async Task<UserResponseDto?> GetUserByIdAsync(
        int id,
        int? allowedCompanyId = null)
    {
        var query = _context.Users
            .AsNoTracking()
            .Include(user => user.Company)
            .Where(user => user.Id == id);

        if (allowedCompanyId.HasValue)
        {
            query = query.Where(user =>
                user.CompanyId == allowedCompanyId.Value &&
                !user.IsAdmin &&
                user.SystemUser);
        }

        var user = await query.FirstOrDefaultAsync();

        return user is null ? null : MapToResponse(user);
    }

    public async Task<UserResponseDto?> UpdateMyProfileAsync(
        int userId,
        UpdateMyProfileRequestDto request)
    {
        var user = await _context.Users
            .FirstOrDefaultAsync(existingUser => existingUser.Id == userId);

        if (user is null)
        {
            return null;
        }

        var name = request.Name.Trim();

        if (await _context.Users.AnyAsync(existingUser =>
            existingUser.Id != userId &&
            existingUser.CompanyId == user.CompanyId &&
            existingUser.Name == name))
        {
            throw new InvalidOperationException(
                "A user with this name already exists in the selected company.");
        }

        user.Name = name;
        user.PhoneNumber = request.PhoneNumber?.Trim();

        await _context.SaveChangesAsync();

        return await GetRequiredUserResponseAsync(userId);
    }

    public async Task<UserResponseDto?> UpdateUserAsync(
        int id,
        UpdateUserRequestDto request,
        int? allowedCompanyId = null)
    {
        var query = _context.Users
            .Where(user => user.Id == id);

        if (allowedCompanyId.HasValue)
        {
            query = query.Where(user =>
                user.CompanyId == allowedCompanyId.Value &&
                !user.IsAdmin &&
                user.SystemUser);

            if (request.IsAdmin || !request.SystemUser)
            {
                throw new UnauthorizedAccessException(
                    "Admins can only update Normal users.");
            }

            // Prevent moving a user to another company.
            request.CompanyId = allowedCompanyId.Value;
        }

        var user = await query.FirstOrDefaultAsync();

        if (user is null)
        {
            return null;
        }

        var email = request.Email.Trim().ToLowerInvariant();
        var name = request.Name.Trim();

        ValidateRole(request.IsAdmin, request.SystemUser);

        if (await _context.Users.AnyAsync(existingUser =>
            existingUser.Id != id &&
            existingUser.CompanyId == request.CompanyId &&
            existingUser.Name == name))
        {
            throw new InvalidOperationException(
                "A user with this name already exists in the selected company.");
        }

        if (await _context.Users.AnyAsync(existingUser =>
            existingUser.Id != id && existingUser.Email == email))
        {
            throw new InvalidOperationException(
                "A user with this email already exists.");
        }

        await EnsureCompanyExistsAsync(
            request.CompanyId,
            request.IsAdmin,
            request.SystemUser);

        user.Name = name;
        user.Email = email;
        user.PhoneNumber = request.PhoneNumber?.Trim();
        user.IsActive = request.IsActive;
        user.IsAdmin = request.IsAdmin;
        user.SystemUser = request.SystemUser;
        user.CompanyId = request.CompanyId;

        await _context.SaveChangesAsync();

        return await GetRequiredUserResponseAsync(user.Id);
    }

    public async Task<bool> DeleteUserAsync(
        int id,
        int? allowedCompanyId = null)
    {
        var query = _context.Users
            .Where(user => user.Id == id);

        if (allowedCompanyId.HasValue)
        {
            query = query.Where(user =>
                user.CompanyId == allowedCompanyId.Value &&
                !user.IsAdmin &&
                user.SystemUser);
        }

        var user = await query.FirstOrDefaultAsync();

        if (user is null)
        {
            return false;
        }

        _context.Users.Remove(user);
        await _context.SaveChangesAsync();

        return true;
    }

    private async Task EnsureCompanyExistsAsync(
        int? companyId,
        bool isAdmin,
        bool systemUser)
    {
        var isEskaUser = isAdmin && !systemUser;

        if (!isEskaUser && !companyId.HasValue)
        {
            throw new ArgumentException(
                "A company is required for Admin and Normal users.");
        }

        if (companyId.HasValue &&
            !await _context.Companies.AnyAsync(company =>
                company.Id == companyId.Value))
        {
            throw new KeyNotFoundException(
                "The selected company was not found.");
        }
    }

    private static void ValidateRole(bool isAdmin, bool systemUser)
    {
        if (!isAdmin && !systemUser)
        {
            throw new ArgumentException(
                "The selected user role is invalid.");
        }
    }

    private async Task<UserResponseDto> GetRequiredUserResponseAsync(
        int id)
    {
        var user = await _context.Users
            .AsNoTracking()
            .Include(user => user.Company)
            .FirstAsync(user => user.Id == id);

        return MapToResponse(user);
    }

    private static UserResponseDto MapToResponse(User user)
    {
        return new UserResponseDto
        {
            Id = user.Id,
            Name = user.Name,
            Email = user.Email,
            PhoneNumber = user.PhoneNumber,
            IsActive = user.IsActive,
            IsAdmin = user.IsAdmin,
            SystemUser = user.SystemUser,
            CompanyId = user.CompanyId,
            CompanyName = user.Company?.Name
        };
    }
}
