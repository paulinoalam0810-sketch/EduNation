using Microsoft.EntityFrameworkCore;
using EduNation.Application.Abstractions.Persistence;
using EduNation.Domain.Entities;
namespace EduNation.Infrastructure.Persistence.Repositories;
public sealed class InstitutionSubjectRepository : IInstitutionSubjectRepository
{
    private readonly ApplicationDbContext _context;
    public InstitutionSubjectRepository(ApplicationDbContext context) => _context=context;
    public Task<InstitutionSubject?> GetByIdAsync(Guid id,CancellationToken cancellationToken)
        => _context.InstitutionSubjects.FirstOrDefaultAsync(x=>x.Id==id && x.IsEnabled,cancellationToken);
}
