using BugTrack.Models;
using BugTrack.Models.Enums;

namespace BugTrack.Repositories;

public interface ITestRunRepository
{
    Task<TestRun?> GetByIdAsync(int id);

    Task AddAsync(TestRun testRun);

    Task UpdateAsync(TestRun testRun);

    Task<bool> IsLinkedToBugAsync(int testRunId);

    Task<int> CountAsync();

    Task<Dictionary<TestResult, int>> GetCountsByResultAsync();

    Task<List<TestRun>> GetRecentAsync(int count);

    Task<int> SaveChangesAsync();
}
