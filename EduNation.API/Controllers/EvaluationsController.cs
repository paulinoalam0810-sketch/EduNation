using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using EduNation.Application.Abstractions.Persistence;
using EduNation.Application.Grades;

namespace EduNation.API.Controllers
{
    [Route("api/evaluations")]
    [ApiController]
    [Authorize(Policy = "Permission:grades.read")]
    public class EvaluationsController : ControllerBase
    {
        private readonly CreateEvaluationUseCase _createUseCase;
        private readonly GetEvaluationByIdUseCase _getByIdUseCase;
        private readonly GetEvaluationsByCourseSectionUseCase _getBySectionUseCase;
        private readonly UpdateEvaluationUseCase _updateUseCase;
        private readonly DeactivateEvaluationUseCase _deactivateUseCase;
        private readonly PublishEvaluationUseCase _publishUseCase;
        private readonly IInstitutionNotificationService _notifications;
        private readonly ILogger<EvaluationsController> _logger;

        public EvaluationsController(
            CreateEvaluationUseCase createUseCase,
            GetEvaluationByIdUseCase getByIdUseCase,
            GetEvaluationsByCourseSectionUseCase getBySectionUseCase,
            UpdateEvaluationUseCase updateUseCase,
            DeactivateEvaluationUseCase deactivateUseCase,
            PublishEvaluationUseCase publishUseCase,
            IInstitutionNotificationService notifications,
            ILogger<EvaluationsController> logger)
        {
            _createUseCase = createUseCase;
            _getByIdUseCase = getByIdUseCase;
            _getBySectionUseCase = getBySectionUseCase;
            _updateUseCase = updateUseCase;
            _deactivateUseCase = deactivateUseCase;
            _publishUseCase = publishUseCase;
            _notifications = notifications;
            _logger = logger;
        }

        [Authorize(Policy = "Permission:grades.manage")]
        [HttpPost]
        public async Task<IActionResult> CreateEvaluation(EvaluationRequest request, CancellationToken cancellationToken)
        {
            var evaluation = await _createUseCase.ExecuteAsync(request, cancellationToken);
            return CreatedAtAction(nameof(GetEvaluationById), new { id = evaluation.Id }, evaluation);
        }

        [HttpGet("{id:guid}")]
        public async Task<IActionResult> GetEvaluationById(Guid id, CancellationToken cancellationToken)
        {
            var evaluation = await _getByIdUseCase.ExecuteAsync(id, cancellationToken);
            return Ok(evaluation);
        }

        [HttpGet("course-section/{courseSectionId:guid}")]
        public async Task<IActionResult> GetEvaluationsByCourseSection(Guid courseSectionId, CancellationToken cancellationToken)
        {
            var evaluations = await _getBySectionUseCase.ExecuteAsync(courseSectionId, cancellationToken);
            return Ok(evaluations);
        }

        [Authorize(Policy = "Permission:grades.manage")]
        [HttpPut("{id:guid}")]
        public async Task<IActionResult> UpdateEvaluation(Guid id, EvaluationRequest request, CancellationToken cancellationToken)
        {
            var evaluation = await _updateUseCase.ExecuteAsync(id, request, cancellationToken);
            return Ok(evaluation);
        }

        [Authorize(Policy = "Permission:grades.manage")]
        [HttpPost("{id:guid}/publish")]
        public async Task<IActionResult> PublishEvaluation(Guid id, CancellationToken cancellationToken)
        {
            var evaluation = await _publishUseCase.ExecuteAsync(id, cancellationToken);
            try
            {
                await _notifications.NotifyEvaluationPublishedAsync(id, cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                _logger.LogError(exception,
                    "Evaluation {EvaluationId} was published, but its notifications could not be dispatched.", id);
            }
            return Ok(evaluation);
        }

        [Authorize(Policy = "Permission:grades.manage")]
        [HttpDelete("{id:guid}")]
        public async Task<IActionResult> DeactivateEvaluation(Guid id, CancellationToken cancellationToken)
        {
            await _deactivateUseCase.ExecuteAsync(id, cancellationToken);
            return NoContent();
        }
    }
}
