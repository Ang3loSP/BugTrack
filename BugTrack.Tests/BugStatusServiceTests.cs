using BugTrack.Models.Enums;
using BugTrack.Services;
using Xunit;

namespace BugTrack.Tests;

public class BugStatusServiceTests
{
    private readonly BugStatusService _service = new();

    [Fact]
    public void CanTransition_NewToInProgress_ReturnsTrue()
    {
        Assert.True(_service.CanTransition(BugStatus.New, BugStatus.InProgress));
    }

    [Fact]
    public void CanTransition_NewToClosed_ReturnsTrue()
    {
        Assert.True(_service.CanTransition(BugStatus.New, BugStatus.Closed));
    }

    [Fact]
    public void CanTransition_InProgressToFixed_ReturnsTrue()
    {
        Assert.True(_service.CanTransition(BugStatus.InProgress, BugStatus.Fixed));
    }

    [Fact]
    public void CanTransition_InProgressToClosed_ReturnsTrue()
    {
        Assert.True(_service.CanTransition(BugStatus.InProgress, BugStatus.Closed));
    }

    [Fact]
    public void CanTransition_FixedToRetest_ReturnsTrue()
    {
        Assert.True(_service.CanTransition(BugStatus.Fixed, BugStatus.Retest));
    }

    [Fact]
    public void CanTransition_FixedToClosed_ReturnsTrue()
    {
        Assert.True(_service.CanTransition(BugStatus.Fixed, BugStatus.Closed));
    }

    [Fact]
    public void CanTransition_RetestToClosed_ReturnsTrue()
    {
        Assert.True(_service.CanTransition(BugStatus.Retest, BugStatus.Closed));
    }

    [Fact]
    public void CanTransition_RetestToReopened_ReturnsTrue()
    {
        Assert.True(_service.CanTransition(BugStatus.Retest, BugStatus.Reopened));
    }

    [Fact]
    public void CanTransition_ClosedToReopened_ReturnsTrue()
    {
        Assert.True(_service.CanTransition(BugStatus.Closed, BugStatus.Reopened));
    }

    [Fact]
    public void CanTransition_ReopenedToInProgress_ReturnsTrue()
    {
        Assert.True(_service.CanTransition(BugStatus.Reopened, BugStatus.InProgress));
    }

    [Fact]
    public void CanTransition_ReopenedToClosed_ReturnsTrue()
    {
        Assert.True(_service.CanTransition(BugStatus.Reopened, BugStatus.Closed));
    }

    [Fact]
    public void CanTransition_NewToFixed_ReturnsFalse()
    {
        Assert.False(_service.CanTransition(BugStatus.New, BugStatus.Fixed));
    }

    [Fact]
    public void CanTransition_NewToRetest_ReturnsFalse()
    {
        Assert.False(_service.CanTransition(BugStatus.New, BugStatus.Retest));
    }

    [Fact]
    public void CanTransition_NewToReopened_ReturnsFalse()
    {
        Assert.False(_service.CanTransition(BugStatus.New, BugStatus.Reopened));
    }

    [Fact]
    public void CanTransition_InProgressToRetest_ReturnsFalse()
    {
        Assert.False(_service.CanTransition(BugStatus.InProgress, BugStatus.Retest));
    }

    [Fact]
    public void CanTransition_InProgressToReopened_ReturnsFalse()
    {
        Assert.False(_service.CanTransition(BugStatus.InProgress, BugStatus.Reopened));
    }

    [Fact]
    public void CanTransition_FixedToInProgress_ReturnsFalse()
    {
        Assert.False(_service.CanTransition(BugStatus.Fixed, BugStatus.InProgress));
    }

    [Fact]
    public void CanTransition_FixedToNew_ReturnsFalse()
    {
        Assert.False(_service.CanTransition(BugStatus.Fixed, BugStatus.New));
    }

    [Fact]
    public void CanTransition_RetestToNew_ReturnsFalse()
    {
        Assert.False(_service.CanTransition(BugStatus.Retest, BugStatus.New));
    }

    [Fact]
    public void CanTransition_RetestToInProgress_ReturnsFalse()
    {
        Assert.False(_service.CanTransition(BugStatus.Retest, BugStatus.InProgress));
    }

    [Fact]
    public void CanTransition_ClosedToNew_ReturnsFalse()
    {
        Assert.False(_service.CanTransition(BugStatus.Closed, BugStatus.New));
    }

    [Fact]
    public void CanTransition_ClosedToInProgress_ReturnsFalse()
    {
        Assert.False(_service.CanTransition(BugStatus.Closed, BugStatus.InProgress));
    }

    [Fact]
    public void CanTransition_ClosedToFixed_ReturnsFalse()
    {
        Assert.False(_service.CanTransition(BugStatus.Closed, BugStatus.Fixed));
    }

    [Fact]
    public void CanTransition_ClosedToRetest_ReturnsFalse()
    {
        Assert.False(_service.CanTransition(BugStatus.Closed, BugStatus.Retest));
    }

    [Fact]
    public void CanTransition_SameStatus_ReturnsFalse()
    {
        Assert.False(_service.CanTransition(BugStatus.New, BugStatus.New));
        Assert.False(_service.CanTransition(BugStatus.Closed, BugStatus.Closed));
    }

    [Fact]
    public void GetAvailableTransitions_New_ReturnsInProgressAndClosed()
    {
        var available = _service.GetAvailableTransitions(BugStatus.New);
        Assert.Equal(2, available.Count);
        Assert.Contains(BugStatus.InProgress, available);
        Assert.Contains(BugStatus.Closed, available);
    }

    [Fact]
    public void GetAvailableTransitions_Closed_ReturnsReopenedOnly()
    {
        var available = _service.GetAvailableTransitions(BugStatus.Closed);
        Assert.Single(available);
        Assert.Contains(BugStatus.Reopened, available);
    }

    [Fact]
    public void GetStatusDisplayName_ReturnsCorrectLabels()
    {
        Assert.Equal("New", _service.GetStatusDisplayName(BugStatus.New));
        Assert.Equal("In Progress", _service.GetStatusDisplayName(BugStatus.InProgress));
        Assert.Equal("Fixed", _service.GetStatusDisplayName(BugStatus.Fixed));
        Assert.Equal("Retest", _service.GetStatusDisplayName(BugStatus.Retest));
        Assert.Equal("Closed", _service.GetStatusDisplayName(BugStatus.Closed));
        Assert.Equal("Reopened", _service.GetStatusDisplayName(BugStatus.Reopened));
    }
}
