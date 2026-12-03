using BugTrack.Data;
using BugTrack.Models;
using BugTrack.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace BugTrack.Repositories;

public class TestCaseRepository : ITestCaseRepository
{
    private readonly ApplicationDbContext _context;

    public TestCaseRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<TestCase>> GetAllAsync(
        string? module = null,
        TestPriority? priority = null,
        string? searchTerm = null,
        string? sortBy = null,
        string? sortDir = null,
        int page = 1,
        int pageSize = 20)
    {
        var query = _context.TestCases.Include(tc => tc.TestRuns).AsQueryable();

        if (!string.IsNullOrEmpty(module))
            query = query.Where(tc => tc.Module != null && tc.Module.Contains(module));

        if (priority.HasValue)
            query = query.Where(tc => tc.Priority == priority.Value);

        if (!string.IsNullOrEmpty(searchTerm))
        {
            query = query.Where(tc => tc.Title.Contains(searchTerm) ||
                                     tc.Steps.Contains(searchTerm) ||
                                     tc.ExpectedResult.Contains(searchTerm));
        }

        query = (sortDir ?? "desc").Equals("asc", StringComparison.OrdinalIgnoreCase)
            ? query.OrderBy(tc => EF.Property<object>(tc, sortBy ?? "CreatedDate"))
            : query.OrderByDescending(tc => EF.Property<object>(tc, sortBy ?? "CreatedDate"));

        if (page < 1) page = 1;
        pageSize = Math.Clamp(pageSize, 1, 100);

        return await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
    }

    public async Task<int> CountAsync(
        string? module = null,
        TestPriority? priority = null,
        string? searchTerm = null)
    {
        var query = _context.TestCases.AsQueryable();

        if (!string.IsNullOrEmpty(module))
            query = query.Where(tc => tc.Module != null && tc.Module.Contains(module));

        if (priority.HasValue)
            query = query.Where(tc => tc.Priority == priority.Value);

        if (!string.IsNullOrEmpty(searchTerm))
        {
            query = query.Where(tc => tc.Title.Contains(searchTerm) ||
                                     tc.Steps.Contains(searchTerm) ||
                                     tc.ExpectedResult.Contains(searchTerm));
        }

        return await query.CountAsync();
    }

    public async Task<TestCase?> GetByIdAsync(int id) =>
        await _context.TestCases.Include(tc => tc.TestRuns).ThenInclude(tr => tr.LinkedBug)
            .FirstOrDefaultAsync(tc => tc.Id == id);

    public async Task AddAsync(TestCase testCase)
    {
        _context.TestCases.Add(testCase);
    }

    public async Task UpdateAsync(TestCase testCase)
    {
        _context.TestCases.Update(testCase);
    }

    public async Task DeleteAsync(TestCase testCase)
    {
        _context.TestCases.Remove(testCase);
    }

    public async Task<int> TestRunCountAsync(int testCaseId) =>
        await _context.TestRuns.CountAsync(tr => tr.TestCaseId == testCaseId);

    public async Task<List<string>> GetDistinctModulesAsync() =>
        await _context.TestCases
            .Where(tc => tc.Module != null)
            .Select(tc => tc.Module!)
            .Distinct()
            .ToListAsync();

    public async Task<Dictionary<TestPriority, int>> GetCountsByPriorityAsync() =>
        await _context.TestCases
            .GroupBy(tc => tc.Priority)
            .ToDictionaryAsync(g => g.Key, g => g.Count());

    public async Task<int> SaveChangesAsync() =>
        await _context.SaveChangesAsync();
}
