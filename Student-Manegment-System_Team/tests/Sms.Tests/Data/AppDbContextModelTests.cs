using Microsoft.EntityFrameworkCore;
using Sms.Web.Data;
using Sms.Web.Models;

namespace Sms.Tests.Data;

public class AppDbContextModelTests
{
    [Fact]
    public void OnModelCreating_AllRelationships_UseRestrictDeleteBehavior()
    {
        using var context = CreateContext();
        var foreignKeys = context.Model.GetEntityTypes()
            .SelectMany(entityType => entityType.GetForeignKeys());

        Assert.All(foreignKeys, foreignKey => Assert.Equal(DeleteBehavior.Restrict, foreignKey.DeleteBehavior));
    }

    [Fact]
    public void OnModelCreating_UniqueConstraints_AreConfigured()
    {
        using var context = CreateContext();
        var uniqueIndexes = new[]
        {
            (typeof(Student), new[] { nameof(Student.UserId) }),
            (typeof(Doctor), new[] { nameof(Doctor.UserId) }),
            (typeof(Course), new[] { nameof(Course.Code) }),
            (typeof(Enrollment), new[] { nameof(Enrollment.StudentId), nameof(Enrollment.CourseId) }),
            (typeof(Attendance), new[] { nameof(Attendance.EnrollmentId), nameof(Attendance.DateUtc) }),
            (typeof(Grade), new[] { nameof(Grade.EnrollmentId), nameof(Grade.GradeType) })
        };

        foreach (var (entityType, propertyNames) in uniqueIndexes)
        {
            var hasUniqueIndex = context.Model.FindEntityType(entityType)!
                .GetIndexes()
                .Any(index =>
                    index.IsUnique &&
                    index.Properties.Select(property => property.Name).SequenceEqual(propertyNames));

            Assert.True(hasUniqueIndex, $"Missing unique index on {entityType.Name}.");
        }
    }

    [Fact]
    public void OnModelCreating_SoftDeleteEntities_ApplyQueryFilters()
    {
        using var context = CreateContext();

        Assert.NotEmpty(context.Model.FindEntityType(typeof(Student))!.GetDeclaredQueryFilters());
        Assert.NotEmpty(context.Model.FindEntityType(typeof(Doctor))!.GetDeclaredQueryFilters());
        Assert.NotEmpty(context.Model.FindEntityType(typeof(Course))!.GetDeclaredQueryFilters());
        Assert.NotEmpty(context.Model.FindEntityType(typeof(Enrollment))!.GetDeclaredQueryFilters());
        Assert.NotEmpty(context.Model.FindEntityType(typeof(Attendance))!.GetDeclaredQueryFilters());
        Assert.NotEmpty(context.Model.FindEntityType(typeof(Grade))!.GetDeclaredQueryFilters());
        Assert.Empty(context.Model.FindEntityType(typeof(ApplicationUser))!.GetDeclaredQueryFilters());
    }

    [Fact]
    public void OnModelCreating_TimestampsAndSoftDelete_UseUtcAndFalseDefaults()
    {
        using var context = CreateContext();
        var softDeletableTypes = new[]
        {
            typeof(ApplicationUser),
            typeof(Student),
            typeof(Doctor),
            typeof(Course)
        };

        foreach (var clrType in softDeletableTypes)
        {
            var entityType = context.Model.FindEntityType(clrType)!;

            Assert.Equal(false, entityType.FindProperty(nameof(ApplicationUser.IsDeleted))!.GetDefaultValue());
            Assert.Equal(
                "GETUTCDATE()",
                entityType.FindProperty(nameof(ApplicationUser.CreatedAtUtc))!.GetDefaultValueSql());
        }

        Assert.Equal(
            "GETUTCDATE()",
            context.Model.FindEntityType(typeof(Enrollment))!
                .FindProperty(nameof(Enrollment.EnrollDateUtc))!
                .GetDefaultValueSql());
    }

    private static AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=SmsDb;Trusted_Connection=True")
            .Options;

        return new AppDbContext(options);
    }
}
