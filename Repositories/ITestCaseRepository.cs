using BugTrack.Models;
using BugTrack.Models.Enums;

namespace BugTrack.Repositories;

public interface ITestCaseRepository
{
    Task<List<TestCase>> GetAllAsync(
        string? module = null,
        TestPriority? priority = null,
        string? searchTerm = null,
        string? sortBy = null,
        string? sortDir = null,
        int page = 1,
        int pageSize = 20);

    Task<int> CountAsync(
        string? module = null,
        TestPriority? priority = null,
        string? searchTerm = null);

    Task<TestCase?> GetByIdAsync(int id);

    Task AddAsync(TestCase testCase);

    Task UpdateAsync(TestCase testCase);

    Task DeleteAsync(TestCase testCase);

    Task<int> TestRunCountAsync(int testCaseId);

    Task<List<string>> GetDistinctModulesAsync();

    Task<Dictionary<TestPriority, int>> GetCountsByPriorityAsync();

    Task<int> SaveChangesAsync();
}
