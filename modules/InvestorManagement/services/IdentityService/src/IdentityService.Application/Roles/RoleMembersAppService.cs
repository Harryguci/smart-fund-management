using System;
using System.Linq;
using System.Threading.Tasks;
using IdentityService.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Application.Dtos;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.Identity;

namespace IdentityService.Roles;

public class RoleMembersAppService : IdentityServiceAppService, IRoleMembersAppService
{
    private readonly IDbContextProvider<IdentityServiceDbContext> _dbContextProvider;

    public RoleMembersAppService(IDbContextProvider<IdentityServiceDbContext> dbContextProvider)
    {
        _dbContextProvider = dbContextProvider;
    }

    public async Task<PagedResultDto<RoleMemberDto>> GetListAsync(Guid roleId, GetRoleMembersInput input)
    {
        var dbContext = await _dbContextProvider.GetDbContextAsync();

        var query =
            from userRole in dbContext.Set<IdentityUserRole>()
            join user in dbContext.Users on userRole.UserId equals user.Id
            where userRole.RoleId == roleId
            select user;

        if (!string.IsNullOrWhiteSpace(input.Filter))
        {
            var filter = input.Filter.Trim();
            query = query.Where(u =>
                (u.UserName != null && u.UserName.Contains(filter)) ||
                (u.Email != null && u.Email.Contains(filter)) ||
                (u.Name != null && u.Name.Contains(filter)) ||
                (u.Surname != null && u.Surname.Contains(filter)));
        }

        var totalCount = await query.CountAsync();

        query = ApplySorting(query, input.Sorting);

        var users = await query
            .Skip(input.SkipCount)
            .Take(input.MaxResultCount)
            .Select(u => new RoleMemberDto
            {
                Id = u.Id,
                UserName = u.UserName,
                Email = u.Email,
                Name = u.Name,
                Surname = u.Surname,
                IsActive = u.IsActive
            })
            .ToListAsync();

        return new PagedResultDto<RoleMemberDto>(totalCount, users);
    }

    private static IQueryable<IdentityUser> ApplySorting(IQueryable<IdentityUser> query, string? sorting)
    {
        if (string.IsNullOrWhiteSpace(sorting))
        {
            return query.OrderBy(u => u.UserName);
        }

        var trimmed = sorting.Trim();
        var isDesc = trimmed.EndsWith(" desc", StringComparison.OrdinalIgnoreCase);
        var field = isDesc ? trimmed[..^5].Trim() : trimmed;

        return field.ToLowerInvariant() switch
        {
            "username" => isDesc ? query.OrderByDescending(u => u.UserName) : query.OrderBy(u => u.UserName),
            "email" => isDesc ? query.OrderByDescending(u => u.Email) : query.OrderBy(u => u.Email),
            "name" => isDesc ? query.OrderByDescending(u => u.Name) : query.OrderBy(u => u.Name),
            "surname" => isDesc ? query.OrderByDescending(u => u.Surname) : query.OrderBy(u => u.Surname),
            "isactive" => isDesc ? query.OrderByDescending(u => u.IsActive) : query.OrderBy(u => u.IsActive),
            _ => query.OrderBy(u => u.UserName)
        };
    }
}

