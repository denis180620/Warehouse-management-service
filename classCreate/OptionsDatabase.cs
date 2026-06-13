using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.EntityFrameworkCore.Metadata;
using System.ComponentModel;
using System.Reflection.Metadata;
using WebCompositionService.Server.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using WebCompositionService.Server.DTOModel;

namespace ResultsApiCalculation.ClassCraete
{
    public class OptionsDatabase : IdentityDbContext<User, Role, int>  // ← ИСПРАВЛЕНО!
    {
        public DbSet<Tourniquest> Tourniquests { get; set; }
        public DbSet<Composition> Compositions { get; set; }
        public DbSet<UserRefreshToken> UserRefreshTokens { get; set; }
        public DbSet<HistoryOperation> HistoryOperations { get; set; }

        public OptionsDatabase(DbContextOptions<OptionsDatabase> options) : base(options) { }

        private OptionsDatabase() { }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);  // ← ВАЖНО! Должен быть первым

            // Настройка Tourniquest
            modelBuilder.Entity<Tourniquest>(entity =>
            {
                entity.HasOne(t => t.Composition)
                    .WithMany()
                    .HasForeignKey("CompositionId")
                    .OnDelete(DeleteBehavior.SetNull);

                entity.HasIndex(t => t.DateTime)
                    .HasDatabaseName("IX_Tourniquest_DateTime");

                entity.HasIndex(t => t.Name)
                    .IsUnique()
                    .HasDatabaseName("IX_Tourniquest_Name");
            });

            // Настройка Composition
            modelBuilder.Entity<Composition>(entity =>
            {
                entity.HasIndex(c => c.Cell)
                    .IsUnique()
                    .HasDatabaseName("IX_Composition_Cell");
            });

            // Настройка UserRefreshToken (только один раз!)
            modelBuilder.Entity<UserRefreshToken>(entity =>
            {
                entity.ToTable("RefreshTokens");
                entity.HasKey(e => e.Id);
                entity.HasIndex(e => e.Token).IsUnique();

                entity.HasOne(e => e.user)
                    .WithMany()
                    .HasForeignKey(e => e.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // Настройка Identity таблиц (переименование)
            modelBuilder.Entity<User>(entity =>
            {
                entity.ToTable("Users");
            });

            modelBuilder.Entity<Role>(entity =>
            {
                entity.ToTable("Roles");
            });

            modelBuilder.Entity<IdentityUserClaim<int>>(entity =>
            {
                entity.ToTable("UserClaims");
            });

            modelBuilder.Entity<IdentityUserRole<int>>(entity =>
            {
                entity.ToTable("UserRoles");
            });

            modelBuilder.Entity<IdentityUserLogin<int>>(entity =>
            {
                entity.ToTable("UserLogins");
            });

            modelBuilder.Entity<IdentityRoleClaim<int>>(entity =>
            {
                entity.ToTable("RoleClaims");
            });

            modelBuilder.Entity<IdentityUserToken<int>>(entity =>
            {
                entity.ToTable("UserTokens");
            });
        }
    }

    public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<OptionsDatabase>
    {
        public OptionsDatabase CreateDbContext(string[] args)
        {
            var optionsBuilder = new DbContextOptionsBuilder<OptionsDatabase>();

            // Используйте правильный порт 5433 (как у вас в системе)
            optionsBuilder.UseNpgsql("Host=localhost;Port=5433;Database=WebCompositionDb;Username=postgres;Password=postgres");

            return new OptionsDatabase(optionsBuilder.Options);
        }
    }
}
