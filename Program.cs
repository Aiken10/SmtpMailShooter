using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SmtpMailShooter.Data;
using SmtpMailShooter.Models;
using SmtpMailShooter.Services;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Data Protection keys are stored in the database, so they survive redeployments.
builder.Services.AddDataProtection()
    .SetApplicationName("OrionLegals.SmtpMailShooter")
    .PersistKeysToDbContext<AppDbContext>();

builder.Services.AddScoped<IPasswordHasher<AdminUser>, PasswordHasher<AdminUser>>();
builder.Services.AddScoped<SmtpCredentialProtector>();
builder.Services.AddScoped<SmtpEmailSender>();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Login";
        options.AccessDeniedPath = "/Login";
        options.Cookie.Name = "SmtpMailShooter.Auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.SlidingExpiration = true;
        options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
    });
builder.Services.AddAuthorization();

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("login", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}
app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

// Creates/updates the database from migrations and adds a default admin when none exists.
// Default login: admin / Admin@12345  (change it from the "Change Password" page)
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();

    if (!await db.AdminUsers.AnyAsync())
    {
        const string defaultUsername = "admin";
        const string defaultPassword = "Admin@12345";

        var admin = new AdminUser
        {
            Username = defaultUsername,
            CreatedUtc = DateTime.UtcNow
        };

        admin.PasswordHash = scope.ServiceProvider
            .GetRequiredService<IPasswordHasher<AdminUser>>()
            .HashPassword(admin, defaultPassword);

        db.AdminUsers.Add(admin);
        await db.SaveChangesAsync();
    }

    if (!await db.EmailTemplates.AnyAsync())
    {
        const string footer = "This email and any attachments are confidential and intended only for the addressee.";
        const string signature = "<p style=\"margin-top:24px;\">Kind regards,<br><strong>[Your Name]</strong><br>[Designation]<br>Orion Legals<br>[Phone] &middot; [Email]</p>";
        static string Wrap(string inner, string footer) =>
            "<div style=\"background:#f4f5f7;padding:24px 0;font-family:Arial,Helvetica,sans-serif;\">" +
            "<table align=\"center\" width=\"600\" cellpadding=\"0\" cellspacing=\"0\" style=\"max-width:600px;width:100%;background:#ffffff;border:1px solid #e3e5e8;\">" +
            "<tr><td style=\"background:#1f2a44;color:#ffffff;padding:18px 24px;font-size:18px;font-weight:bold;\">Orion Legals</td></tr>" +
            "<tr><td style=\"padding:24px;color:#222222;font-size:15px;line-height:1.6;\">" + inner + "</td></tr>" +
            "<tr><td style=\"padding:16px 24px;background:#f4f5f7;color:#777777;font-size:12px;\">" + footer + "</td></tr>" +
            "</table></div>";

        var now = DateTime.UtcNow;
        EmailTemplate T(string name, string subject, string inner) => new()
        {
            Name = name,
            Subject = subject,
            HtmlBody = Wrap(inner + signature, footer),
            CreatedUtc = now,
            UpdatedUtc = now
        };

        db.EmailTemplates.AddRange(
            T("Client notice", "Important notice from Orion Legals",
              "<p>Dear [Client Name],</p><p>We are writing to inform you about the following:</p>" +
              "<p style=\"background:#fff8e1;border-left:4px solid #f0b429;padding:12px 16px;\">[Write the notice details here]</p>" +
              "<p>Please contact us if you have any questions.</p>"),
            T("Document request", "Documents required for [Matter / Case Name]",
              "<p>Dear [Client Name],</p><p>To proceed with <strong>[Matter / Case Name]</strong>, please send us the following by <strong>[Date]</strong>:</p>" +
              "<ol><li>[Document 1]</li><li>[Document 2]</li><li>[Document 3]</li></ol><p>Clear scanned copies are sufficient.</p>"),
            T("Appointment confirmation", "Appointment confirmation: [Date] at [Time]",
              "<p>Dear [Client Name],</p><p>This is to confirm your appointment on <strong>[Date]</strong> at <strong>[Time]</strong>, at [Office address / Meeting link].</p>" +
              "<p>If you need to reschedule, please let us know at least 24 hours in advance.</p>"),
            T("Follow-up", "Following up: [Subject]",
              "<p>Dear [Client Name],</p><p>I am following up on my earlier email regarding <strong>[Subject]</strong>. Could you please update us by <strong>[Date]</strong>?</p>"),
            T("Payment reminder", "Payment reminder: Invoice [Invoice No.]",
              "<p>Dear [Client Name],</p><p>This is a gentle reminder that invoice <strong>[Invoice No.]</strong> for <strong>[Amount]</strong> was due on <strong>[Due Date]</strong>.</p>" +
              "<p>If you have already paid, please share the payment reference with us.</p>")
        );
        await db.SaveChangesAsync();
    }
}

// no-store stops browsers from caching pages that may contain email content
app.Use(async (context, next) =>
{
    var h = context.Response.Headers;
    h["X-Content-Type-Options"] = "nosniff";
    h["X-Frame-Options"] = "DENY";
    h["Referrer-Policy"] = "no-referrer";
    //h["Cache-Control"] = "no-store";
    await next();
});

app.MapGet("/", context =>
{
    context.Response.Redirect("/Login");
    return Task.CompletedTask;
});

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Account}/{action=Login}/{id?}");

app.Run();
