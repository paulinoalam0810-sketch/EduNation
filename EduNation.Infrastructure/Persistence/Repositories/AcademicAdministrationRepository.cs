using Microsoft.EntityFrameworkCore;
using EduNation.Application.Abstractions.Persistence;
using EduNation.Application.Exceptions;
using EduNation.Domain.Entities;
namespace EduNation.Infrastructure.Persistence.Repositories;
public sealed class AcademicAdministrationRepository : IAcademicAdministrationRepository
{
 private readonly ApplicationDbContext _db; public AcademicAdministrationRepository(ApplicationDbContext db)=>_db=db;
 public async Task<IReadOnlyList<Campus>> GetCampusesAsync(CancellationToken ct)=>await _db.Campuses.AsNoTracking().OrderBy(x=>x.Name).ToListAsync(ct);
 public Task<Campus?> GetCampusAsync(Guid id,CancellationToken ct)=>_db.Campuses.FirstOrDefaultAsync(x=>x.Id==id,ct);
 public async Task<Campus> AddCampusAsync(Campus x,CancellationToken ct){await using var tx=await _db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable,ct);var active=await _db.Campuses.Where(c=>c.IsActive).ToListAsync(ct);if(active.Count==0||!active.Any(c=>c.IsMain))x.SetMain(true);if(x.IsMain){foreach(var main in active.Where(c=>c.IsMain))main.SetMain(false);if(active.Any(c=>c.IsMain))await _db.SaveChangesAsync(ct);}await _db.Campuses.AddAsync(x,ct);await _db.SaveChangesAsync(ct);await tx.CommitAsync(ct);return x;}
 public async Task DeactivateCampusAsync(Campus x,CancellationToken ct){await using var tx=await _db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable,ct);var hasOtherActiveMain=await _db.Campuses.AnyAsync(c=>c.Id!=x.Id&&c.IsActive&&c.IsMain,ct);if(x.IsMain||!hasOtherActiveMain){var replacement=await _db.Campuses.Where(c=>c.IsActive&&c.Id!=x.Id).OrderBy(c=>c.CreatedAt).FirstOrDefaultAsync(ct);if(replacement is null)throw new ConflictException("The only active campus cannot be deactivated. Add or select another active campus first.");var currentMains=await _db.Campuses.Where(c=>c.IsMain&&c.Id!=x.Id).ToListAsync(ct);foreach(var main in currentMains)main.SetMain(false);if(currentMains.Count>0)await _db.SaveChangesAsync(ct);replacement.SetMain(true);}x.Deactivate();await _db.SaveChangesAsync(ct);await tx.CommitAsync(ct);}
 public async Task SaveCampusAsync(Campus x,CancellationToken ct)
 {
  await using var tx=await _db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable,ct);
  if(x.IsMain)
  {
   var mains=await _db.Campuses.Where(c=>c.IsMain&&c.Id!=x.Id).ToListAsync(ct);
   foreach(var main in mains)main.SetMain(false);
   x.SetMain(false);
   await _db.SaveChangesAsync(ct);
   x.SetMain(true);
  }
  else if(!await _db.Campuses.AnyAsync(c=>c.Id!=x.Id&&c.IsActive&&c.IsMain,ct))
  {
   throw new ConflictException("An institution must always have one active main campus. Select another campus as main before changing this one.");
  }
  await _db.SaveChangesAsync(ct);
  await tx.CommitAsync(ct);
 }
 public async Task<IReadOnlyList<EducationLevelDefinition>> GetStandardLevelsAsync(CancellationToken ct)=>await _db.EducationLevelDefinitions.AsNoTracking().OrderBy(x=>x.SortOrder).ToListAsync(ct);
 public async Task<IReadOnlyList<InstitutionEducationLevel>> GetInstitutionLevelsAsync(CancellationToken ct)=>await _db.InstitutionEducationLevels.AsNoTracking().OrderBy(x=>x.SortOrder).ToListAsync(ct);
 public Task<InstitutionEducationLevel?> GetInstitutionLevelAsync(Guid id,CancellationToken ct)=>_db.InstitutionEducationLevels.FirstOrDefaultAsync(x=>x.Id==id,ct);
 public async Task<InstitutionEducationLevel> AddInstitutionLevelAsync(InstitutionEducationLevel x,CancellationToken ct){await _db.InstitutionEducationLevels.AddAsync(x,ct);await _db.SaveChangesAsync(ct);return x;}
 public async Task SaveInstitutionLevelAsync(InstitutionEducationLevel x,CancellationToken ct)=>await _db.SaveChangesAsync(ct);
 public async Task<IReadOnlyList<EducationGrade>> GetGradesAsync(Guid levelId,CancellationToken ct)=>await _db.EducationGrades.AsNoTracking().Where(x=>x.InstitutionEducationLevelId==levelId).OrderBy(x=>x.SortOrder).ToListAsync(ct);
 public Task<EducationGrade?> GetGradeAsync(Guid id,CancellationToken ct)=>_db.EducationGrades.FirstOrDefaultAsync(x=>x.Id==id,ct);
 public async Task<EducationGrade> AddGradeAsync(EducationGrade x,CancellationToken ct){await _db.EducationGrades.AddAsync(x,ct);await _db.SaveChangesAsync(ct);return x;}
 public async Task SaveGradeAsync(EducationGrade x,CancellationToken ct)=>await _db.SaveChangesAsync(ct);
 public async Task<IReadOnlyList<SubjectCatalogItem>> GetCatalogAsync(CancellationToken ct)=>await _db.SubjectCatalogItems.AsNoTracking().Where(x=>x.IsActive).OrderBy(x=>x.Name).ToListAsync(ct);
 public Task<SubjectCatalogItem?> GetCatalogItemAsync(Guid id,CancellationToken ct)=>_db.SubjectCatalogItems.FirstOrDefaultAsync(x=>x.Id==id&&x.IsActive,ct);
 public async Task<SubjectCatalogItem> AddCatalogItemAsync(SubjectCatalogItem x,CancellationToken ct){await _db.SubjectCatalogItems.AddAsync(x,ct);await _db.SaveChangesAsync(ct);return x;}
 public async Task<IReadOnlyList<InstitutionSubject>> GetInstitutionSubjectsAsync(CancellationToken ct)=>await _db.InstitutionSubjects.AsNoTracking().OrderBy(x=>x.DisplayName).ToListAsync(ct);
 public Task<InstitutionSubject?> GetInstitutionSubjectAsync(Guid id,CancellationToken ct)=>_db.InstitutionSubjects.FirstOrDefaultAsync(x=>x.Id==id,ct);
 public async Task<InstitutionSubject> AddInstitutionSubjectAsync(InstitutionSubject x,CancellationToken ct){await _db.InstitutionSubjects.AddAsync(x,ct);await _db.SaveChangesAsync(ct);return x;}
 public async Task SaveInstitutionSubjectAsync(InstitutionSubject x,CancellationToken ct)=>await _db.SaveChangesAsync(ct);
 public async Task<SubjectCatalogRequest> AddSubjectRequestAsync(SubjectCatalogRequest x,CancellationToken ct){await _db.SubjectCatalogRequests.AddAsync(x,ct);await _db.SaveChangesAsync(ct);return x;}
 public async Task<IReadOnlyList<SubjectCatalogRequest>> GetSubjectRequestsAsync(CancellationToken ct)=>await _db.SubjectCatalogRequests.AsNoTracking().ToListAsync(ct);
 public Task<SubjectCatalogRequest?> GetSubjectRequestAsync(Guid id,CancellationToken ct)=>_db.SubjectCatalogRequests.FirstOrDefaultAsync(x=>x.Id==id,ct);
 public async Task SaveSubjectRequestAsync(SubjectCatalogRequest x,CancellationToken ct)=>await _db.SaveChangesAsync(ct);
 public async Task ReviewSubjectRequestAsync(SubjectCatalogRequest request,SubjectCatalogItem? catalogItem,CancellationToken ct){if(catalogItem is not null)await _db.SubjectCatalogItems.AddAsync(catalogItem,ct);await _db.SaveChangesAsync(ct);}
 public async Task<IReadOnlyList<Guardian>> GetGuardiansAsync(CancellationToken ct)=>await _db.Guardians.AsNoTracking().OrderBy(x=>x.LastName).ThenBy(x=>x.FirstName).ToListAsync(ct);
 public Task<Guardian?> GetGuardianAsync(Guid id,CancellationToken ct)=>_db.Guardians.FirstOrDefaultAsync(x=>x.Id==id,ct);
 public async Task<Guardian> AddGuardianAsync(Guardian x,CancellationToken ct){await _db.Guardians.AddAsync(x,ct);await _db.SaveChangesAsync(ct);return x;}
 public async Task<StudentGuardian> AddStudentGuardianAsync(StudentGuardian x,CancellationToken ct){await _db.StudentGuardians.AddAsync(x,ct);await _db.SaveChangesAsync(ct);return x;}
 public Task<StudentGuardian?> GetStudentGuardianAsync(Guid id,CancellationToken ct)=>_db.StudentGuardians.FirstOrDefaultAsync(x=>x.Id==id,ct);
 public async Task<IReadOnlyList<StudentGuardian>> GetStudentGuardiansAsync(Guid studentId,CancellationToken ct)=>await _db.StudentGuardians.AsNoTracking().Where(x=>x.StudentId==studentId).ToListAsync(ct);
 public async Task SaveStudentGuardianAsync(StudentGuardian x,CancellationToken ct)=>await _db.SaveChangesAsync(ct);
 public async Task<StudentTransfer> RecordTransferAsync(Student student,StudentTransfer x,CancellationToken ct){await _db.StudentTransfers.AddAsync(x,ct);await _db.SaveChangesAsync(ct);return x;}
 public async Task<IReadOnlyList<StudentTransfer>> GetTransfersAsync(Guid studentId,CancellationToken ct)=>await _db.StudentTransfers.AsNoTracking().Where(x=>x.StudentId==studentId).OrderByDescending(x=>x.EffectiveDate).ToListAsync(ct);
}
