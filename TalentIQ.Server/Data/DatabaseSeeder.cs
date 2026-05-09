using Microsoft.AspNetCore.Identity;
using TalentIQ.Server.Models;

namespace TalentIQ.Server.Data;

public class DatabaseSeeder
{
	private readonly RoleManager<IdentityRole> _roleManager;
	private readonly UserManager<ApplicationUser> _userManager;

	public DatabaseSeeder(
		RoleManager<IdentityRole> roleManager,
		UserManager<ApplicationUser> userManager)
	{
		_roleManager = roleManager;
		_userManager = userManager;
	}

	public async Task SeedAsync()
	{
		// Seed roles
		string[] roles = ["Interviewer", "Candidate", "Admin"];

		foreach (var role in roles)
		{
			if (!await _roleManager.RoleExistsAsync(role))
				await _roleManager.CreateAsync(new IdentityRole(role));
		}

		// Seed a default admin (dev only — remove for production)
		const string adminEmail = "admin@talentiq.dev";
		if (await _userManager.FindByEmailAsync(adminEmail) is null)
		{
			var admin = new ApplicationUser
			{
				UserName = adminEmail,
				Email = adminEmail,
				FullName = "TalentIQ Admin",
				Role = "Admin"
			};

			var result = await _userManager.CreateAsync(admin, "Admin@1234!");
			if (result.Succeeded)
				await _userManager.AddToRoleAsync(admin, "Admin");
		}
	}
}