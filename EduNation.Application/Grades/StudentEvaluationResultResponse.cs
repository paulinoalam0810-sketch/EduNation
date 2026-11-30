namespace EduNation.Application.Grades;

public sealed class StudentEvaluationResultResponse
{
    public Guid EvaluationId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateOnly EvaluationDate { get; set; }
    public decimal MaxScore { get; set; }
    public decimal Weight { get; set; }
    public decimal? Score { get; set; }
    public decimal? Percentage { get; set; }
    public string? Comments { get; set; }
    public bool IsGraded => Score.HasValue;
}
