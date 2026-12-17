using EduNation.Application.Abstractions.Tenancy;
using EduNation.Domain.Entities;
using EduNation.Infrastructure.Persistence;
using EduNation.Infrastructure.Persistence.Interceptors;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

const string secretId="64625717-6c05-4845-805d-51f6c27358ba";
var apply=args.Contains("--apply",StringComparer.OrdinalIgnoreCase);
if(args.Any(x=>x is not "--apply" and not "--help")) throw new ArgumentException("Use --help or --apply.");
if(args.Contains("--help",StringComparer.OrdinalIgnoreCase)){Console.WriteLine("Read-only dry run by default; --apply seeds Demo Academy local SQL Express.");return;}
if(Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")!="Development") throw new InvalidOperationException("Development environment required.");
var secretPath=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"Microsoft","UserSecrets",secretId,"secrets.json");
var cfg=new ConfigurationBuilder().AddJsonFile(secretPath,false).Build();
var csb=new SqlConnectionStringBuilder(cfg.GetConnectionString("DefaultConnection")??throw new InvalidOperationException("Missing connection."));
var allowed=new[]{@".\SQLEXPRESS",@"(local)\SQLEXPRESS",@"localhost\SQLEXPRESS",$@"{Environment.MachineName}\SQLEXPRESS"};
if(!allowed.Contains(csb.DataSource,StringComparer.OrdinalIgnoreCase))throw new InvalidOperationException("Only local SQL Express is allowed.");
csb.InitialCatalog="EduNation";csb.IntegratedSecurity=true;csb.TrustServerCertificate=true;csb.UserID="";csb.Password="";
var connection=csb.ConnectionString;var tenantId=Guid.Parse("d1000000-0000-4000-8000-000000000101");
var services=new ServiceCollection();services.AddLogging(b=>b.SetMinimumLevel(LogLevel.Warning));services.AddDataProtection();
services.AddScoped<ITenantContext>(_=>new DemoTenantContext(tenantId));services.AddScoped<TenantSessionContextInterceptor>();
services.AddDbContext<ApplicationDbContext>((sp,o)=>{o.UseSqlServer(connection);o.AddInterceptors(sp.GetRequiredService<TenantSessionContextInterceptor>());});
await using var provider=services.BuildServiceProvider();await using var scope=provider.CreateAsyncScope();
var db=scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();await using var tx=await db.Database.BeginTransactionAsync();
var institution=await db.Institutions.IgnoreQueryFilters().SingleOrDefaultAsync(x=>x.Id==tenantId&&x.Code=="EDUNATION-DEMO")??throw new InvalidOperationException("Official Demo Academy missing.");
var catalog=await db.SubjectCatalogItems.IgnoreQueryFilters().SingleOrDefaultAsync(x=>x.Code=="DEMO-MATH");
var section=await db.CourseSections.SingleOrDefaultAsync(x=>x.Code=="DEMO-A");
var subject=section is null ? null : await db.InstitutionSubjects.SingleOrDefaultAsync(x=>x.Id==section.InstitutionSubjectId);
var period=await db.AcademicPeriods.SingleOrDefaultAsync(x=>x.Code=="DEMO-2026-2027");
var course=await db.Courses.SingleOrDefaultAsync(x=>x.Code=="DEMO-MATH-01");
var emails=Enumerable.Range(1,5).Select(i=>$"alumno.demo{i:00}@edunation.test").ToArray();
var students=await db.Students.Where(x=>emails.Contains(x.Email)).ToListAsync();
var teacher=await db.Teachers.SingleOrDefaultAsync(x=>x.Email=="teacher@access.edunation.test");
var markers=new[]{subject is not null,period is not null,course is not null,section is not null,students.Count>0};
if(markers.Any(x=>x)&&!(subject is not null&&period is not null&&course is not null&&section is not null&&students.Count==5))throw new InvalidOperationException("Partial demo academic sample found; refusing changes.");
if(students.Count==5&&section is not null){var n=await db.Enrollments.CountAsync(x=>x.CourseSectionId==section.Id&&students.Select(s=>s.Id).Contains(x.StudentId));if(n!=5)throw new InvalidOperationException("Existing sample has incomplete enrollments.");Console.WriteLine("Existing sample verified; no changes required.");await tx.RollbackAsync();return;}
if(!apply){Console.WriteLine($"DRY RUN OK | {institution.Name} | {csb.DataSource}/EduNation");Console.WriteLine($"Teacher profile: {(teacher is null?"will create":"found")}");Console.WriteLine("Would create 1 subject, 1 period, 1 course, 1 section, 5 students and 5 enrollments. No changes made.");await tx.RollbackAsync();return;}
if(catalog is null){
 await using var catConn=new SqlConnection(connection);await catConn.OpenAsync();await using var catTx=(SqlTransaction)await catConn.BeginTransactionAsync();
 var catServices=new ServiceCollection();catServices.AddLogging();catServices.AddDataProtection();catServices.AddScoped<ITenantContext>(_=>new DemoTenantContext(null));catServices.AddScoped<TenantSessionContextInterceptor>();
 catServices.AddDbContext<ApplicationDbContext>((sp,o)=>{o.UseSqlServer(catConn);o.AddInterceptors(sp.GetRequiredService<TenantSessionContextInterceptor>());});
 await using var cp=catServices.BuildServiceProvider();await using var cscope=cp.CreateAsyncScope();var cdb=cscope.ServiceProvider.GetRequiredService<ApplicationDbContext>();await cdb.Database.UseTransactionAsync(catTx);
 catalog=new SubjectCatalogItem("DEMO-MATH","MatemÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â¡ticas","Asignatura de demostraciÃƒÆ’Ã†â€™Ãƒâ€ Ã¢â‚¬â„¢ÃƒÆ’Ã¢â‚¬Â ÃƒÂ¢Ã¢â€šÂ¬Ã¢â€žÂ¢ÃƒÆ’Ã†â€™ÃƒÂ¢Ã¢â€šÂ¬Ã…Â¡ÃƒÆ’Ã¢â‚¬Å¡Ãƒâ€šÃ‚Â³n de EduNation.");cdb.SubjectCatalogItems.Add(catalog);await cdb.SaveChangesAsync();await catTx.CommitAsync();
}
teacher??=new Teacher("Laura","Docente","teacher@access.edunation.test");if(teacher.Id!=Guid.Empty&&!await db.Teachers.AnyAsync(x=>x.Id==teacher.Id))db.Teachers.Add(teacher);
subject??=new InstitutionSubject(catalog.Id,"Matem\u00E1ticas");db.InstitutionSubjects.Add(subject);
period??=new AcademicPeriod("A\u00F1o escolar 2026-2027","DEMO-2026-2027",new DateOnly(2026,8,15),new DateOnly(2027,6,30));db.AcademicPeriods.Add(period);
course??=new Course("DEMO-MATH-01","Matem\u00E1ticas I","Curso de demostraci\u00F3n para validar el flujo acad\u00E9mico.",4);db.Courses.Add(course);
await db.SaveChangesAsync();
section=new CourseSection(course.Id,period.Id,teacher.Id,"DEMO-A","Secci\u00F3n A \u00B7 Matem\u00E1ticas",30);section.AssignInstitutionSubject(subject.Id);db.CourseSections.Add(section);await db.SaveChangesAsync();
var first=new[]{"Mateo","Sof\u00EDa","Daniel","Valentina","Gabriel"};
var last=new[]{"Estudiante","Mart\u00EDnez","Rodr\u00EDguez","Fern\u00E1ndez","P\u00E9rez"};
for(var i=0;i<5;i++)db.Students.Add(new Student(first[i],last[i],emails[i],new DateOnly(2010+i,3+i,10+i)));
await db.SaveChangesAsync();var created=await db.Students.Where(x=>emails.Contains(x.Email)).ToListAsync();
foreach(var s in created)db.Enrollments.Add(new Enrollment(s.Id,section.Id));await db.SaveChangesAsync();await tx.CommitAsync();
Console.WriteLine("CREATED: 1 subject, 1 period, 1 course, 1 section, 1 teacher, 5 students, 5 enrollments.");
sealed class DemoTenantContext(Guid? id):ITenantContext{public Guid? InstitutionId{get;}=id;public string? UserId=>"official-demo-academic-seeder";public bool IsSuperAdmin=>false;public IReadOnlyCollection<Guid> AllowedInstitutionIds=>InstitutionId is Guid value?[value]:Array.Empty<Guid>();}
