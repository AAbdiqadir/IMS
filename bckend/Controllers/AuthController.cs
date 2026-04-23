using bckend.DTOs;
using bckend.Enums;
using bckend.Models;
using bckend.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace bckend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController(UserManager<AppUser> userManager, SignInManager<AppUser> signInManager, IJwtTokenService jwtTokenService) : ControllerBase
{
    [HttpPost("login")]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest request)
    {
        var user = await userManager.FindByNameAsync(request.UserName);
        if (user is null || !user.IsActive)
        {
            return Unauthorized("Invalid credentials or inactive account.");
        }

        var signIn = await signInManager.CheckPasswordSignInAsync(user, request.Password, false);
        if (!signIn.Succeeded)
        {
            return Unauthorized("Invalid credentials.");
        }

        var roles = await userManager.GetRolesAsync(user);
        if (roles.Count == 0)
        {
            return Unauthorized("User has no assigned role.");
        }

        var role = roles[0];
        if (role == UserRole.FoodServer)
        {
            return Forbid("Food Server role is restricted from fridge/application access.");
        }

        var (token, expiresAtUtc) = jwtTokenService.Generate(user, role);

        return Ok(new LoginResponse(token, user.UserName ?? string.Empty, user.FullName, role, expiresAtUtc));
    }
}
