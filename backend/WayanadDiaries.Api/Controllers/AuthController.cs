using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using WayanadDiaries.Api.Dtos;
using WayanadDiaries.Api.Models;
using WayanadDiaries.Api.Services;

namespace WayanadDiaries.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IJwtTokenService _jwtTokenService;

    public AuthController(UserManager<ApplicationUser> userManager, IJwtTokenService jwtTokenService)
    {
        _userManager = userManager;
        _jwtTokenService = jwtTokenService;
    }

    [HttpPost("register")]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest request)
    {
        // Admin accounts are seeded at startup, never self-registered.
        if (request.Role != Roles.Guest && request.Role != Roles.StayOwner)
            return BadRequest("Role must be either Guest or StayOwner.");

        var existing = await _userManager.FindByEmailAsync(request.Email);
        if (existing is not null)
            return Conflict("An account with this email already exists.");

        var user = new ApplicationUser
        {
            UserName = request.Email,
            Email = request.Email,
            FullName = request.FullName,
        };

        var createResult = await _userManager.CreateAsync(user, request.Password);
        if (!createResult.Succeeded)
            return BadRequest(createResult.Errors.Select(e => e.Description));

        await _userManager.AddToRoleAsync(user, request.Role);

        var token = _jwtTokenService.CreateToken(user, new List<string> { request.Role });
        return Ok(new AuthResponse(token, user.Id, user.FullName, user.Email!, new List<string> { request.Role }));
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user is null || !await _userManager.CheckPasswordAsync(user, request.Password))
            return Unauthorized("Invalid email or password.");

        var roles = await _userManager.GetRolesAsync(user);
        var token = _jwtTokenService.CreateToken(user, roles);
        return Ok(new AuthResponse(token, user.Id, user.FullName, user.Email!, roles.ToList()));
    }
}
