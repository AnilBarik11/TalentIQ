using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using TalentIQ.Server.Models;

namespace TalentIQ.Server.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AccountController : ControllerBase
{
	private readonly SignInManager<ApplicationUser> _signInManager;
	private readonly UserManager<ApplicationUser> _userManager;

	public AccountController(
		SignInManager<ApplicationUser> signInManager,
		UserManager<ApplicationUser> userManager)
	{
		_signInManager = signInManager;
		_userManager = userManager;
	}

	[AllowAnonymous]
	[HttpPost("login")]
	public async Task<IActionResult> Login([FromBody] LoginRequest request)
	{
		var user = await _userManager.FindByEmailAsync(request.Email);
		if (user is null)
			return Unauthorized(new { message = "Invalid email or password." });

		var result = await _signInManager.PasswordSignInAsync(
			user, request.Password,
			isPersistent: true,
			lockoutOnFailure: false);

		if (!result.Succeeded)
			return Unauthorized(new { message = "Invalid email or password." });

		// Get role from Identity
		var roles = await _userManager.GetRolesAsync(user);
		var role = roles.FirstOrDefault() ?? user.Role ?? "Candidate";

		return Ok(new
		{
			success = true,
			role = role,
			fullName = user.FullName,
			email = user.Email,    // ← use this as identifier
			userId = user.Email
		});
	}

	[HttpPost("logout")]
	public async Task<IActionResult> Logout()
	{
		await _signInManager.SignOutAsync();
		return Ok();
	}
}

public record LoginRequest(string Email, string Password);
