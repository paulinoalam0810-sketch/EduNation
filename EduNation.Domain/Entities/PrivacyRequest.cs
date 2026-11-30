namespace EduNation.Domain.Entities;

public enum PrivacyRequestType { DataAccess = 1, Erasure = 2 }
public enum PrivacyRequestStatus { Pending = 1, InReview = 2, Approved = 3, Rejected = 4, Fulfilled = 5, Cancelled = 6 }

public sealed class PrivacyRequest
{
    public Guid Id { get; private set; }
    public Guid InstitutionId { get; private set; }
    public string RequesterUserId { get; private set; } = string.Empty;
    public PrivacyRequestType Type { get; private set; }
    public PrivacyRequestStatus Status { get; private set; }
    public string? Description { get; private set; }
    public string? ResolutionNote { get; private set; }
    public string? ReviewedByUserId { get; private set; }
    public DateTimeOffset RequestedAt { get; private set; }
    public DateTimeOffset? ReviewedAt { get; private set; }

    private PrivacyRequest() { }

    public PrivacyRequest(Guid institutionId, string requesterUserId, PrivacyRequestType type, string? description)
    {
        if (institutionId == Guid.Empty) throw new ArgumentException("Institution is required.", nameof(institutionId));
        if (string.IsNullOrWhiteSpace(requesterUserId)) throw new ArgumentException("Requester is required.", nameof(requesterUserId));
        if (!Enum.IsDefined(type)) throw new ArgumentOutOfRangeException(nameof(type));
        if (description?.Length > 2000) throw new ArgumentException("Description cannot exceed 2000 characters.", nameof(description));
        Id = Guid.NewGuid();
        InstitutionId = institutionId;
        RequesterUserId = requesterUserId;
        Type = type;
        Status = PrivacyRequestStatus.Pending;
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        RequestedAt = DateTimeOffset.UtcNow;
    }

    public void Cancel(string requesterUserId)
    {
        if (!string.Equals(RequesterUserId, requesterUserId, StringComparison.Ordinal))
            throw new UnauthorizedAccessException("Only the requester can cancel this request.");
        if (Status != PrivacyRequestStatus.Pending)
            throw new InvalidOperationException("Only pending requests can be cancelled.");
        Status = PrivacyRequestStatus.Cancelled;
    }

    public void Review(string reviewerUserId, PrivacyRequestStatus status, string note)
    {
        if (string.IsNullOrWhiteSpace(reviewerUserId)) throw new ArgumentException("Reviewer is required.", nameof(reviewerUserId));
        if (status is not (PrivacyRequestStatus.InReview or PrivacyRequestStatus.Approved or PrivacyRequestStatus.Rejected or PrivacyRequestStatus.Fulfilled))
            throw new ArgumentOutOfRangeException(nameof(status));
        if (Status is PrivacyRequestStatus.Fulfilled or PrivacyRequestStatus.Rejected or PrivacyRequestStatus.Cancelled)
            throw new InvalidOperationException("This request is already closed.");
        if (status == PrivacyRequestStatus.InReview && Status != PrivacyRequestStatus.Pending)
            throw new InvalidOperationException("Only pending requests can enter review.");
        if (status is PrivacyRequestStatus.Approved or PrivacyRequestStatus.Rejected && Status != PrivacyRequestStatus.InReview)
            throw new InvalidOperationException("Only requests under review can be approved or rejected.");
        if (status == PrivacyRequestStatus.Fulfilled && Status != PrivacyRequestStatus.Approved)
            throw new InvalidOperationException("Only approved requests can be marked as fulfilled.");
        if (status is PrivacyRequestStatus.Rejected or PrivacyRequestStatus.Fulfilled && string.IsNullOrWhiteSpace(note))
            throw new ArgumentException("A resolution note is required.", nameof(note));
        if (note?.Length > 2000) throw new ArgumentException("Resolution note cannot exceed 2000 characters.", nameof(note));
        Status = status;
        ReviewedByUserId = reviewerUserId;
        ReviewedAt = DateTimeOffset.UtcNow;
        ResolutionNote = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
    }
}
