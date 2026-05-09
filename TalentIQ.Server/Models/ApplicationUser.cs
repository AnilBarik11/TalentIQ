using Microsoft.AspNetCore.Identity;

namespace TalentIQ.Server.Models;

public class ApplicationUser : IdentityUser
{
	public string FullName { get; set; } = "";
	public string Role { get; set; } = "";
	public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
	public bool IsActive { get; set; } = true;
}
