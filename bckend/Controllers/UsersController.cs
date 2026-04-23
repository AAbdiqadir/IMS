using bckend.DTOs;
using bckend.Enums;
using bckend.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace bckend.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = UserRole.HeadChef)]
public class UsersController(UserManager<AppUser> userManager, RoleManager<IdentityRole> roleManager) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult> GetUsers()
    {
        var users = await userManager.Users.OrderBy(u => u.UserName).ToListAsync();
        var response = new List<object>();

        foreach (var user in users)
        {
            var roles = await userManager.GetRolesAsync(user);
            response.Add(new
            {
                user.Id,
                user.UserName,
                user.FullName,
                user.Email,
                user.IsActive,
                Role = roles.FirstOrDefault() ?? "None"
            });
        }

        return Ok(response);
    }

    [HttpPost]
    public async Task<ActionResult> CreateUser(CreateUserRequest request)
    {
        if (!await roleManager.RoleExistsAsync(request.Role))
        {
            return BadRequest("Invalid role.");
        }

        var existing = await userManager.FindByNameAsync(request.UserName);
        if (existing is not null)
        {
            return Conflict("Username already exists.");
        }

        var user = new AppUser
        {
            UserName = request.UserName,
            Email = request.Email,
            FullName = request.FullName,
            IsActive = true,
            EmailConfirmed = true
        };

        var created = await userManager.CreateAsync(user, request.Password);
        if (!created.Succeeded)
        {
            return BadRequest(created.Errors);
        }

        await userManager.AddToRoleAsync(user, request.Role);
        return Ok("User created.");
    }

    [HttpPut("{id}/status")]
    public async Task<ActionResult> UpdateStatus(string id, UpdateUserStatusRequest request)
    {
        var user = await userManager.FindByIdAsync(id);
        if (user is null)
        {
            return NotFound("User not found.");
        }

        user.IsActive = request.IsActive;
        await userManager.UpdateAsync(user);

        return Ok("User status updated.");
    }

    [HttpDelete("{id}")]
    public async Task<ActionResult> DeleteUser(string id)
    {
        var user = await userManager.FindByIdAsync(id);
        if (user is null)
        {
            return NotFound("User not found.");
        }

        await userManager.DeleteAsync(user);
        return Ok("User removed.");
    }
}
