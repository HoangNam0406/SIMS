using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace SIMS.Data
{
    public interface IUserService
    {
        Task<List<ApplicationUser>> GetAllAsync();
        Task<ApplicationUser?> GetByIdAsync(string id);
        Task<IdentityResult> CreateAsync(ApplicationUser user, string password, string role);
        Task<IdentityResult> UpdateAsync(ApplicationUser user, string? newRole = null);
        Task<IdentityResult> DeleteAsync(string id);
        Task<IList<string>> GetRolesAsync(string id);
        Task<bool> EnsureRoleExistsAsync(string role);
    }

    public class UserService : IUserService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;

        public UserService(UserManager<ApplicationUser> userManager, RoleManager<IdentityRole> roleManager)
        {
            _userManager = userManager;
            _roleManager = roleManager;
        }

        public async Task<List<ApplicationUser>> GetAllAsync()
        {
            return await _userManager.Users.ToListAsync();
        }

        public async Task<ApplicationUser?> GetByIdAsync(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return null;
            return await _userManager.FindByIdAsync(id);
        }

        public async Task<IList<string>> GetRolesAsync(string id)
        {
            var user = await GetByIdAsync(id);
            if (user == null) return Array.Empty<string>();
            return await _userManager.GetRolesAsync(user);
        }

        public async Task<bool> EnsureRoleExistsAsync(string role)
        {
            if (string.IsNullOrWhiteSpace(role)) return false;
            if (await _roleManager.RoleExistsAsync(role)) return true;
            var r = await _roleManager.CreateAsync(new IdentityRole(role));
            return r.Succeeded;
        }

        public async Task<IdentityResult> CreateAsync(ApplicationUser user, string password, string role)
        {
            if (user == null) throw new ArgumentNullException(nameof(user));

            // Create the user
            var result = await _userManager.CreateAsync(user, password);
            if (!result.Succeeded)
            {
                return result;
            }

            // Ensure role exists and assign
            if (!string.IsNullOrWhiteSpace(role))
            {
                if (!await _roleManager.RoleExistsAsync(role))
                {
                    var rr = await _roleManager.CreateAsync(new IdentityRole(role));
                    if (!rr.Succeeded)
                    {
                        return IdentityResult.Failed(new IdentityError { Description = $"Failed to create role '{role}'" });
                    }
                }

                var addRoleResult = await _userManager.AddToRoleAsync(user, role);
                if (!addRoleResult.Succeeded)
                {
                    return addRoleResult;
                }
            }

            return IdentityResult.Success;
        }

        public async Task<IdentityResult> UpdateAsync(ApplicationUser user, string? newRole = null)
        {
            if (user == null) throw new ArgumentNullException(nameof(user));

            var existing = await _userManager.FindByIdAsync(user.Id);
            if (existing == null) return IdentityResult.Failed(new IdentityError { Description = "User not found" });

            existing.Email = user.Email;
            existing.UserName = user.UserName;
            existing.Name = user.Name;
            existing.StudentId = user.StudentId;
            existing.Avatar = user.Avatar;
            existing.DOB = user.DOB;
            existing.Address = user.Address;

            var updateResult = await _userManager.UpdateAsync(existing);
            if (!updateResult.Succeeded) return updateResult;

            if (!string.IsNullOrWhiteSpace(newRole))
            {
                var roles = await _userManager.GetRolesAsync(existing);

                // If the role is already present, nothing to do
                if (!roles.Contains(newRole))
                {
                    // Ensure role exists
                    if (!await _roleManager.RoleExistsAsync(newRole))
                    {
                        var rr = await _roleManager.CreateAsync(new IdentityRole(newRole));
                        if (!rr.Succeeded)
                        {
                            return IdentityResult.Failed(new IdentityError { Description = $"Failed to create role '{newRole}'" });
                        }
                    }

                    // Remove all non-admin roles and add the new role
                    foreach (var r in roles)
                    {
                        if (r != "Admin")
                        {
                            await _userManager.RemoveFromRoleAsync(existing, r);
                        }
                    }

                    var addResult = await _userManager.AddToRoleAsync(existing, newRole);
                    if (!addResult.Succeeded) return addResult;
                }
            }

            return IdentityResult.Success;
        }

        public async Task<IdentityResult> DeleteAsync(string id)
        {
            var user = await GetByIdAsync(id);
            if (user == null) return IdentityResult.Failed(new IdentityError { Description = "User not found" });
            return await _userManager.DeleteAsync(user);
        }
    }
}
