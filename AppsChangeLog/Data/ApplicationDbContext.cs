using AppsChangeLog.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using AppEntity = AppsChangeLog.Models.Application;

namespace AppsChangeLog.Data
{
    public class ApplicationDbContext: IdentityDbContext<User>
    {
        public ApplicationDbContext(
           DbContextOptions<ApplicationDbContext> options)
           : base(options)
        {
        }

        public DbSet<AppEntity> Applications => Set<AppEntity>();

        public DbSet<Vendor> Vendors => Set<Vendor>();

        public DbSet<ApplicationCategory> ApplicationCategories => Set<ApplicationCategory>();

        public DbSet<ApplicationRelease> ApplicationReleases => Set<ApplicationRelease>();

        public DbSet<ReleaseChange> ReleaseChanges => Set<ReleaseChange>();

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<AppEntity>()
                .HasOne(a => a.Vendor)
                .WithMany(v => v.Applications)
                .HasForeignKey(a => a.VendorId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<AppEntity>()
                .HasOne(a => a.Category)
                .WithMany(c => c.Applications)
                .HasForeignKey(a => a.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<ApplicationRelease>()
                .HasOne(r => r.Application)
                .WithMany(a => a.Releases)
                .HasForeignKey(r => r.ApplicationId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<ApplicationRelease>()
                .HasIndex(r => new { r.ApplicationId, r.VersionNumber })
                .IsUnique();

            builder.Entity<ReleaseChange>()
                .HasOne(c => c.Release)
                .WithMany(r => r.Changes)
                .HasForeignKey(c => c.ReleaseId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<User>()
                .HasOne(u => u.Vendor)
                .WithMany(v => v.Users)
                .HasForeignKey(u => u.VendorID)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
