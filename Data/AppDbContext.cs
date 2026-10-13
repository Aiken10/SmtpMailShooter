using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SmtpMailShooter.Models;

namespace SmtpMailShooter.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options)
    : DbContext(options), IDataProtectionKeyContext
{
    public DbSet<AdminUser> AdminUsers => Set<AdminUser>();
    public DbSet<SmtpConfiguration> SmtpConfigurations => Set<SmtpConfiguration>();
    public DbSet<DataProtectionKey> DataProtectionKeys { get; set; } = null!;
    public DbSet<EmailTemplate> EmailTemplates => Set<EmailTemplate>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<AdminUser>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Username).HasMaxLength(100).IsRequired();
            entity.HasIndex(x => x.Username).IsUnique();
            entity.Property(x => x.PasswordHash).HasMaxLength(500).IsRequired();
        });
        modelBuilder.Entity<SmtpConfiguration>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Host).HasMaxLength(255).IsRequired();
            entity.Property(x => x.Username).HasMaxLength(255).IsRequired();
            entity.Property(x => x.EncryptedPassword).HasMaxLength(4000).IsRequired();
            entity.Property(x => x.FromEmail).HasMaxLength(320).IsRequired();
            entity.Property(x => x.FromName).HasMaxLength(200);
            entity.Property(x => x.Port).IsRequired();
        });
        modelBuilder.Entity<EmailTemplate>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Name).HasMaxLength(150).IsRequired();
            entity.HasIndex(x => x.Name).IsUnique();
            entity.Property(x => x.Subject).HasMaxLength(300);
            entity.Property(x => x.HtmlBody).IsRequired();
        });
    }
}
