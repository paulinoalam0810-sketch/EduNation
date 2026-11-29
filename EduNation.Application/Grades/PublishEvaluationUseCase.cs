using EduNation.Application.Abstractions.Persistence;
using EduNation.Application.Exceptions;
namespace EduNation.Application.Grades;
public sealed class PublishEvaluationUseCase
{
 private readonly IEvaluationRepository _repository;
 public PublishEvaluationUseCase(IEvaluationRepository repository)=>_repository=repository;
 public async Task<EvaluationResponse> ExecuteAsync(Guid id,CancellationToken ct){var x=await _repository.GetByIdAsync(id,ct)??throw new NotFoundException("Evaluation not found.");x.Publish();await _repository.UpdateAsync(x,ct);return CreateEvaluationUseCase.ToResponse(x);}
}
