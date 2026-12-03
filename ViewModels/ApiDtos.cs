using BugTrack.Models.Enums;

namespace BugTrack.ViewModels;

public class BugDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? StepsToReproduce { get; set; }
    public BugSeverity Severity { get; set; }
    public BugPriority Priority { get; set; }
    public BugStatus Status { get; set; }
    public DateTime CreatedDate { get; set; }
    public DateTime? UpdatedDate { get; set; }
    public string? AssignedTo { get; set; }
    public int? LinkedTestRunId { get; set; }
}

public class CreateBugDto
{
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? StepsToReproduce { get; set; }
    public BugSeverity Severity { get; set; }
    public BugPriority Priority { get; set; }
    public string? AssignedTo { get; set; }
}

public class UpdateBugStatusDto
{
    public BugStatus Status { get; set; }
}

public class TestCaseDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Module { get; set; }
    public string? Preconditions { get; set; }
    public string? Steps { get; set; }
    public string? ExpectedResult { get; set; }
    public TestPriority Priority { get; set; }
    public DateTime CreatedDate { get; set; }
    public int TestRunCount { get; set; }
}

public class CreateTestCaseDto
{
    public string Title { get; set; } = string.Empty;
    public string? Module { get; set; }
    public string? Preconditions { get; set; }
    public string? Steps { get; set; }
    public string? ExpectedResult { get; set; }
    public TestPriority Priority { get; set; }
}

public class TestRunDto
{
    public int Id { get; set; }
    public int TestCaseId { get; set; }
    public string? TestCaseTitle { get; set; }
    public DateTime ExecutedDate { get; set; }
    public string ExecutedBy { get; set; } = string.Empty;
    public string? ActualResult { get; set; }
    public TestResult Result { get; set; }
    public string? Notes { get; set; }
    public int? LinkedBugId { get; set; }
}

public class CreateTestRunDto
{
    public int TestCaseId { get; set; }
    public string ExecutedBy { get; set; } = string.Empty;
    public string? ActualResult { get; set; }
    public TestResult Result { get; set; }
    public string? Notes { get; set; }
    public bool CreateBugFromFailure { get; set; }
    public string? BugTitle { get; set; }
    public string? BugDescription { get; set; }
    public string? StepsToReproduce { get; set; }
    public BugSeverity BugSeverity { get; set; }
    public BugPriority BugPriority { get; set; }
}

public class ApiResponse<T>
{
    public bool Success { get; set; } = true;
    public T? Data { get; set; }
    public string? Error { get; set; }
}

public class PagedApiResponse<T> : ApiResponse<T>
{
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalCount { get; set; }
    public int TotalPages { get; set; }
}
