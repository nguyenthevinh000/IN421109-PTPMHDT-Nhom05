using CourseReg.Domain.Entities;

namespace CourseReg.Domain.Repositories;

public interface IRegistrationPeriodRepository
{
    Task<IReadOnlyList<RegistrationPeriod>> GetAllAsync(CancellationToken ct = default);
    Task<RegistrationPeriod?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<bool> HasSectionsAsync(Guid periodId, CancellationToken ct = default);
    Task AddAsync(RegistrationPeriod period, CancellationToken ct = default);
    void Remove(RegistrationPeriod period);
    Task SaveChangesAsync(CancellationToken ct = default);
}
