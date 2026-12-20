using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Sms.Web.Models;

namespace Sms.Web.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Student> Students => Set<Student>();

    public DbSet<Doctor> Doctors => Set<Doctor>();

    public DbSet<Course> Courses => Set<Course>();

    public DbSet<Enrollment> Enrollments => Set<Enrollment>();

    public DbSet<Attendance> Attendances => Set<Attendance>();

    public DbSet<Grade> Grades => Set<Grade>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<IdentityUserClaim<string>>()
            .HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(claim => claim.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<IdentityUserLogin<string>>()
            .HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(login => login.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<IdentityUserToken<string>>()
            .HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(token => token.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<IdentityUserRole<string>>(entity =>
        {
            entity.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(userRole => userRole.UserId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<IdentityRole>()
                .WithMany()
                .HasForeignKey(userRole => userRole.RoleId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<IdentityRoleClaim<string>>()
            .HasOne<IdentityRole>()
            .WithMany()
            .HasForeignKey(claim => claim.RoleId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<ApplicationUser>(entity =>
        {
            entity.Property(user => user.IsDeleted).HasDefaultValue(false);
            entity.Property(user => user.CreatedAtUtc).HasDefaultValueSql("GETUTCDATE()");
        });

        modelBuilder.Entity<Student>(entity =>
        {
            entity.HasQueryFilter(student => !student.IsDeleted);
            entity.HasIndex(student => student.UserId).IsUnique();
            entity.Property(student => student.IsDeleted).HasDefaultValue(false);
            entity.Property(student => student.CreatedAtUtc).HasDefaultValueSql("GETUTCDATE()");
            entity.HasOne(student => student.User)
                .WithOne()
                .HasForeignKey<Student>(student => student.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Doctor>(entity =>
        {
            entity.HasQueryFilter(doctor => !doctor.IsDeleted);
            entity.HasIndex(doctor => doctor.UserId).IsUnique();
            entity.Property(doctor => doctor.IsDeleted).HasDefaultValue(false);
            entity.Property(doctor => doctor.CreatedAtUtc).HasDefaultValueSql("GETUTCDATE()");
            entity.HasOne(doctor => doctor.User)
                .WithOne()
                .HasForeignKey<Doctor>(doctor => doctor.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Course>(entity =>
        {
            entity.HasQueryFilter(course => !course.IsDeleted);
            entity.HasIndex(course => course.Code).IsUnique();
            entity.Property(course => course.IsDeleted).HasDefaultValue(false);
            entity.Property(course => course.CreatedAtUtc).HasDefaultValueSql("GETUTCDATE()");
            entity.HasOne(course => course.Doctor)
                .WithMany(doctor => doctor.Courses)
                .HasForeignKey(course => course.DoctorId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Enrollment>(entity =>
        {
            entity.HasQueryFilter(enrollment =>
                !enrollment.Student.IsDeleted && !enrollment.Course.IsDeleted);
            entity.HasIndex(enrollment => new { enrollment.StudentId, enrollment.CourseId })
                .IsUnique();
            entity.Property(enrollment => enrollment.EnrollDateUtc).HasDefaultValueSql("GETUTCDATE()");
            entity.HasOne(enrollment => enrollment.Student)
                .WithMany(student => student.Enrollments)
                .HasForeignKey(enrollment => enrollment.StudentId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(enrollment => enrollment.Course)
                .WithMany(course => course.Enrollments)
                .HasForeignKey(enrollment => enrollment.CourseId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Attendance>(entity =>
        {
            entity.HasQueryFilter(attendance =>
                !attendance.Enrollment.Student.IsDeleted && !attendance.Enrollment.Course.IsDeleted);
            entity.HasIndex(attendance => new { attendance.EnrollmentId, attendance.DateUtc })
                .IsUnique();
            entity.HasOne(attendance => attendance.Enrollment)
                .WithMany(enrollment => enrollment.Attendances)
                .HasForeignKey(attendance => attendance.EnrollmentId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Grade>(entity =>
        {
            entity.HasQueryFilter(grade =>
                !grade.Enrollment.Student.IsDeleted && !grade.Enrollment.Course.IsDeleted);
            entity.HasIndex(grade => new { grade.EnrollmentId, grade.GradeType })
                .IsUnique();
            entity.Property(grade => grade.Score).HasPrecision(5, 2);
            entity.HasOne(grade => grade.Enrollment)
                .WithMany(enrollment => enrollment.Grades)
                .HasForeignKey(grade => grade.EnrollmentId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
