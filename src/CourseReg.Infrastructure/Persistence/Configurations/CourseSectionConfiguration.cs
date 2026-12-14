using CourseReg.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CourseReg.Infrastructure.Persistence.Configurations;

public class RegistrationPeriodConfiguration : IEntityTypeConfiguration<RegistrationPeriod>
{
    public void Configure(EntityTypeBuilder<RegistrationPeriod> builder)
    {
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Name).HasMaxLength(100).IsRequired();
    }
}

public class CourseSectionConfiguration : IEntityTypeConfiguration<CourseSection>
{
    public void Configure(EntityTypeBuilder<CourseSection> builder)
    {
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Code).HasMaxLength(32).IsRequired();
        builder.Property(s => s.Lecturer).HasMaxLength(150).IsRequired();
        builder.HasIndex(s => s.Code).IsUnique();

        builder.HasOne<Course>()
            .WithMany()
            .HasForeignKey(s => s.CourseId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<RegistrationPeriod>()
            .WithMany()
            .HasForeignKey(s => s.RegistrationPeriodId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.OwnsMany(s => s.Slots, slot =>
        {
            slot.ToTable("CourseSectionSlots");
            slot.WithOwner().HasForeignKey("CourseSectionId");
            slot.Property<int>("Id");
            slot.HasKey("Id");
            slot.Property(x => x.Room).HasMaxLength(50).IsRequired();
        });

        builder.Navigation(s => s.Slots)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
