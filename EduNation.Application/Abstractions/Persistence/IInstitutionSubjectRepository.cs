using EduNation.Domain.Entities;
namespace EduNation.Application.Abstractions.Persistence;
public interface IInstitutionSubjectRepository
{
    Task<InstitutionSubject?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
}
