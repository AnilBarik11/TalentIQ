using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TalentIQ.Server.Models;

namespace TalentIQ.Server.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
	public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
		: base(options) { }

	public DbSet<Interview> Interviews => Set<Interview>();
	public DbSet<Room> Rooms => Set<Room>();
	public DbSet<Submission> Submissions => Set<Submission>();

	protected override void OnModelCreating(ModelBuilder builder)
	{
		base.OnModelCreating(builder);

		// Interview → Interviewer (restrict delete to avoid cascade conflict)
		builder.Entity<Interview>()
			.HasOne(i => i.Interviewer)
			.WithMany()
			.HasForeignKey(i => i.InterviewerId)
			.OnDelete(DeleteBehavior.Restrict);

		// Interview → Candidate
		builder.Entity<Interview>()
			.HasOne(i => i.Candidate)
			.WithMany()
			.HasForeignKey(i => i.CandidateId)
			.OnDelete(DeleteBehavior.Restrict);

		// Interview → Room (one-to-one)
		builder.Entity<Interview>()
			.HasOne(i => i.Room)
			.WithOne(r => r.Interview)
			.HasForeignKey<Room>(r => r.InterviewId)
			.OnDelete(DeleteBehavior.Cascade);

		// Interview → Submissions (one-to-many)
		builder.Entity<Interview>()
			.HasMany(i => i.Submissions)
			.WithOne(s => s.Interview)
			.HasForeignKey(s => s.InterviewId)
			.OnDelete(DeleteBehavior.Cascade);

		// Store enum as string (readable in DB)
		builder.Entity<Interview>()
			.Property(i => i.Status)
			.HasConversion<string>();

		builder.Entity<Submission>()
			.Property(s => s.Status)
			.HasConversion<string>();
	}
}