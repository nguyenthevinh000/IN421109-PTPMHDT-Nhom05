using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace CourseReg.Infrastructure.Persistence;

public class CourseRegDbContextFactory : IDesignTimeDbContextFactory<CourseRegDbContext>
{
    public CourseRegDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<CourseRegDbContext>();
        optionsBuilder.UseNpgsql("Host=localhost;Database=coursereg;Username=postgres;Password=postgres");
        return new CourseRegDbContext(optionsBuilder.Options);
    }
}
