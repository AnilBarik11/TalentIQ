using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using MudBlazor.Services;
using System.Text;
using TalentIQ.Server.Components;
using TalentIQ.Server.Data;
using TalentIQ.Server.Models;
using TalentIQ.Server.Services;
using Hangfire;
using Hangfire.PostgreSql;
using TalentIQ.Server.Jobs;

var builder = WebApplication.CreateBuilder(args);

// ── Blazor ──────────────────────────────────────────────
builder.Services.AddRazorComponents()
	.AddInteractiveServerComponents();

// ── MudBlazor UI ────────────────────────────────────────
builder.Services.AddMudServices();

// ── PostgreSQL + EF Core ────────────────────────────────
builder.Services.AddDbContext<ApplicationDbContext>(options =>
	options.UseNpgsql(
		builder.Configuration.GetConnectionString("DefaultConnection")));

AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);
// ── ASP.NET Identity ────────────────────────────────────
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
	options.Password.RequireDigit = true;
	options.Password.RequiredLength = 8;
	options.Password.RequireUppercase = false;
	options.SignIn.RequireConfirmedAccount = false;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

// ── Cookie config for Blazor Server auth ────────────────
builder.Services.ConfigureApplicationCookie(options =>
{
	options.LoginPath = "/login";
	options.LogoutPath = "/logout";
	options.ExpireTimeSpan = TimeSpan.FromHours(8);
	options.SlidingExpiration = true;
});

// ── JWT Authentication ──────────────────────────────────
builder.Services.AddAuthentication()
	.AddJwtBearer(options =>
	{
		options.TokenValidationParameters = new TokenValidationParameters
		{
			ValidateIssuer = true,
			ValidateAudience = true,
			ValidateLifetime = true,
			ValidateIssuerSigningKey = true,
			ValidIssuer = builder.Configuration["Jwt:Issuer"],
			ValidAudience = builder.Configuration["Jwt:Audience"],
			IssuerSigningKey = new SymmetricSecurityKey(
				Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]!))
		};
	});

builder.Services.AddAuthorization();
builder.Services.AddScoped<TokenService>();
builder.Services.AddScoped<InterviewService>();
builder.Services.AddSignalR();
builder.Services.AddScoped<LiveKitService>();
builder.Services.AddScoped<DatabaseSeeder>();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddHttpClient<CodeExecutionService>(client =>
{
	client.BaseAddress = new Uri("https://glot.io/api/run/");
	client.Timeout = TimeSpan.FromSeconds(30);
});
builder.Services.AddScoped<CodeExecutionService>();
builder.Services.AddScoped<RoomTokenService>();
builder.Services.AddControllers();

// ── HttpClient for Login.razor API calls ─────────────────
builder.Services.AddScoped(sp => new HttpClient
{
	BaseAddress = new Uri("https://localhost:7213/")  // ← your port
});

builder.Services.AddHangfire(config =>
	config.UsePostgreSqlStorage(
		builder.Configuration.GetConnectionString("DefaultConnection")!));

builder.Services.AddHangfireServer();
builder.Services.AddScoped<InterviewReminderJob>();
builder.Services.AddScoped<RoomCleanupJob>();
builder.Services.AddScoped<ExpiredRoomSweepJob>();
builder.Services.AddSingleton<JobSchedulerService>();

var app = builder.Build();

// ── Middleware pipeline ──────────────────────────────────
if (!app.Environment.IsDevelopment())
{
	app.UseExceptionHandler("/Error");
	app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();                  // ← ADD THIS
app.UseAntiforgery();
app.UseAuthentication();
app.UseAuthorization();

app.UseMiddleware<TalentIQ.Server.Middleware.RoomAccessMiddleware>();

app.UseHangfireDashboard("/hangfire", new DashboardOptions
{
	Authorization = []
});

app.MapControllers();              // ← MOVED before MapRazorComponents
app.MapHub<TalentIQ.Server.Hubs.ChatHub>("/chathub")
   .AllowAnonymous();

app.MapRazorComponents<App>()
	.AddInteractiveServerRenderMode();

using (var scope = app.Services.CreateScope())
{
	var db = scope.ServiceProvider
		.GetRequiredService<ApplicationDbContext>();
	await db.Database.MigrateAsync();          // ← ADD THIS

	var seeder = scope.ServiceProvider
		.GetRequiredService<DatabaseSeeder>();
	await seeder.SeedAsync();
}

RecurringJob.AddOrUpdate<ExpiredRoomSweepJob>(
	"sweep-expired-rooms",
	job => job.SweepAsync(),
	Cron.Hourly);

app.Run();