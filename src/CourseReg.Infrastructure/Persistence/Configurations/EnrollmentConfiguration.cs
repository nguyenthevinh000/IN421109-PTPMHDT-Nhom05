using CourseReg.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CourseReg.Infrastructure.Persistence.Configurations;

public class EnrollmentConfiguration : IEntityTypeConfiguration<Enrollment>
{
    public void Configure(EntityTypeBuilder<Enrollment> builder)
    {
        builder.HasKey(e => e.Id);
        builder.HasIndex(e => new { e.StudentId, e.CourseSectionId }).IsUnique();

        builder.HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(e => e.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<CourseSection>()
            .WithMany()
            .HasForeignKey(e => e.CourseSectionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class CompletedCourseConfiguration : IEntityTypeConfiguration<CompletedCourse>
{
    public void Configure(EntityTypeBuilder<CompletedCourse> builder)
    {
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Score).HasPrecision(4, 2);
        builder.HasIndex(c => new { c.StudentId, c.CourseId }).IsUnique();

        builder.HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(c => c.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Course>()
            .WithMany()
            .HasForeignKey(c => c.CourseId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class AppUserConfiguration : IEntityTypeConfiguration<AppUser>
{
    public void Configure(EntityTypeBuilder<AppUser> builder)
    {
        builder.Property(u => u.FullName).HasMaxLength(150).IsRequired();
        builder.Property(u => u.StudentCode).HasMaxLength(32);
        builder.HasIndex(u => u.StudentCode).IsUnique();
    }
}
