using FaceServiceApp.Models;
using Microsoft.EntityFrameworkCore;
using System.Reflection.Emit;

namespace FaceServiceApp.Data
{
    public class FaceServiceDbContext : DbContext
    {
        public FaceServiceDbContext(DbContextOptions<FaceServiceDbContext> options)
            : base(options)
        {
        }

        public DbSet<AuditLog> AuditLogs { get; set; }
        public DbSet<VerificationLog> VerificationLogs { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<AuditLog>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.RequestId).HasMaxLength(100);
                entity.Property(e => e.RequestPath).HasMaxLength(500);
                entity.Property(e => e.RequestMethod).HasMaxLength(10);
                entity.Property(e => e.IpAddress).HasMaxLength(50);
                entity.Property(e => e.Status).HasMaxLength(10);
                entity.Property(e => e.RequestPayload).HasColumnType("longtext");
                entity.Property(e => e.ResponsePayload).HasColumnType("longtext");
                entity.Property(e => e.Exception).HasColumnType("longtext");
            });

            modelBuilder.Entity<VerificationLog>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.RequestId).HasMaxLength(100);
                entity.Property(e => e.UserId).HasMaxLength(100);
                entity.Property(e => e.SessionId).HasMaxLength(200);
                entity.Property(e => e.Provider).HasMaxLength(50);
                entity.Property(e => e.Status).HasMaxLength(50);
            });
        }
    }
}
