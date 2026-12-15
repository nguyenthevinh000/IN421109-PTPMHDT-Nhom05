using CourseReg.Domain.Entities;
using CourseReg.Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace CourseReg.Infrastructure.Persistence;

public class RegistrationPeriodRepository(CourseRegDbContext db) : IRegistrationPeriodRepository
{
    public async Task<IReadOnlyList<RegistrationPeriod>> GetAllAsync(CancellationToken ct = default)
        => await db.RegistrationPeriods.AsNoTracking()
            .OrderBy(period => period.StartsAt)
            .ToListAsync(ct);

    public Task<RegistrationPeriod?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => db.RegistrationPeriods.SingleOrDefaultAsync(period => period.Id == id, ct);

    public Task<bool> HasSectionsAsync(Guid periodId, CancellationToken ct = default)
        => db.CourseSections.AnyAsync(section => section.RegistrationPeriodId == periodId, ct);

    public async Task AddAsync(RegistrationPeriod period, CancellationToken ct = default)
    {
        await db.RegistrationPeriods.AddAsync(period, ct);
    }

    public void Remove(RegistrationPeriod period) => db.RegistrationPeriods.Remove(period);

    public Task SaveChangesAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
}
