using EduNation.Domain.Entities;
using Xunit;

namespace EduNation.Application.Tests;

public sealed class PrivacyEntityTests
{
    [Fact]
    public void PrivacyRequest_CannotBeCancelledByAnotherUser()
    {
        var request = new PrivacyRequest(Guid.NewGuid(), "requester", PrivacyRequestType.Erasure, "Please remove my profile.");

        Assert.Throws<UnauthorizedAccessException>(() => request.Cancel("other-user"));
        Assert.Equal(PrivacyRequestStatus.Pending, request.Status);
    }

    [Fact]
    public void PrivacyRequest_CanBeCancelledByRequesterWhilePending()
    {
        var request = new PrivacyRequest(Guid.NewGuid(), "requester", PrivacyRequestType.DataAccess, null);

        request.Cancel("requester");

        Assert.Equal(PrivacyRequestStatus.Cancelled, request.Status);
    }

    [Fact]
    public void PrivacyRequest_RequiresResolutionNoteWhenRejectedOrFulfilled()
    {
        var rejected = new PrivacyRequest(Guid.NewGuid(), "requester", PrivacyRequestType.Erasure, null);
        var fulfilled = new PrivacyRequest(Guid.NewGuid(), "requester", PrivacyRequestType.DataAccess, null);
        rejected.Review("admin", PrivacyRequestStatus.InReview, "");
        fulfilled.Review("admin", PrivacyRequestStatus.InReview, "");
        fulfilled.Review("admin", PrivacyRequestStatus.Approved, "Approval after review.");

        Assert.Throws<ArgumentException>(() => rejected.Review("admin", PrivacyRequestStatus.Rejected, ""));
        Assert.Throws<ArgumentException>(() => fulfilled.Review("admin", PrivacyRequestStatus.Fulfilled, " "));
    }

    [Fact]
    public void PrivacyRequest_ClosedRequestCannotBeReviewedAgain()
    {
        var request = new PrivacyRequest(Guid.NewGuid(), "requester", PrivacyRequestType.Erasure, null);
        request.Review("admin", PrivacyRequestStatus.InReview, "");
        request.Review("admin", PrivacyRequestStatus.Rejected, "Records must be retained under the applicable policy.");

        Assert.Throws<InvalidOperationException>(() =>
            request.Review("admin", PrivacyRequestStatus.Approved, "Review completed."));
    }

    [Fact]
    public void RetentionPolicy_RejectsInvalidRetentionPeriods()
    {
        var policy = new InstitutionDataRetentionPolicy(Guid.NewGuid(), "admin");

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            policy.Update(0, 7, 7, 30, null, "admin"));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            policy.Update(7, 7, 7, 36501, null, "admin"));
    }

    [Fact]
    public void RetentionPolicy_AllowsUnsetPeriodsUntilInstitutionDefinesItsPolicy()
    {
        var policy = new InstitutionDataRetentionPolicy(Guid.NewGuid(), "admin");

        Assert.Null(policy.AcademicRecordsRetentionYears);
        Assert.Null(policy.FinancialRecordsRetentionYears);
        Assert.Null(policy.DocumentRetentionYears);
        Assert.Null(policy.InactiveAccountRetentionDays);
    }
}
