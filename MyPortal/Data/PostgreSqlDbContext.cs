
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using MyPortal.Models;

namespace MyPortal.Data
{
    public class PostgreSqlDbContext : IdentityDbContext<IdentityUser>
    {
        public PostgreSqlDbContext(
            DbContextOptions<PostgreSqlDbContext> options)
            : base(options)
        {
        }

        public DbSet<Student> Students { get; set; }
        public DbSet<Course> Courses { get; set; }
        public DbSet<Enrollment> Enrollments { get; set; }
        public DbSet<Grade> Grades { get; set; }
        public DbSet<ClassOffering> ClassOfferings { get; set; }
        public DbSet<AuditLog> AuditLogs { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<Student>()
                .HasIndex(s => s.StudentNumber)
                .IsUnique();

            builder.Entity<Course>()
                .HasIndex(c => c.Code)
                .IsUnique();

            builder.Entity<Enrollment>()
                .HasIndex(e => new
                {
                    e.StudentId,
                    e.ClassOfferingId
                })
                .IsUnique();

            builder.Entity<Grade>()
                .Property(g => g.Score)
                .HasPrecision(5, 2);

            builder.Entity<Enrollment>()
                .HasOne(e => e.ClassOffering)
                .WithMany(co => co.Enrollments)
                .HasForeignKey(e => e.ClassOfferingId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<ClassOffering>()
                .HasOne(co => co.Course)
                .WithMany()
                .HasForeignKey(co => co.CourseId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<ClassOffering>()
                .HasOne(co => co.Instructor)
                .WithMany()
                .HasForeignKey(co => co.InstructorId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<ClassOffering>()
                .HasIndex(co => new
                {
                    co.CourseId,
                    co.AcademicYear,
                    co.Term,
                    co.Section
                })
                .IsUnique();
        }
    }
}
