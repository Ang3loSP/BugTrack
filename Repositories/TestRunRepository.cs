using BugTrack.Data;
using BugTrack.Models;
using BugTrack.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace BugTrack.Repositories;

public class TestRunRepository : ITestRunRepository
{
    private readonly ApplicationDbContext _context;

    public TestRunRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<TestRun?> GetByIdAsync(int id) =>
        await _context.TestRuns.Include(tr => tr.TestCase).Include(tr => tr.LinkedBug)
            .FirstOrDefaultAsync(tr => tr.Id == id);

    public async Task AddAsync(TestRun testRun)
    {
        _context.TestRuns.Add(testRun);
    }

    public async Task UpdateAsync(TestRun testRun)
    {
        _context.TestRuns.Update(testRun);
    }

    public async Task<bool> IsLinkedToBugAsync(int testRunId) =>
        await _context.TestRuns.AnyAsync(tr => tr.Id == testRunId && tr.LinkedBugId != null);

    public async Task<int> CountAsync() =>
        await _context.TestRuns.CountAsync();

    public async Task<Dictionary<TestResult, int>> GetCountsByResultAsync() =>
        await _context.TestRuns
            .GroupBy(tr => tr.Result)
            .ToDictionaryAsync(g => g.Key, g => g.Count());

    public async Task<List<TestRun>> GetRecentAsync(int count) =>
        await _context.TestRuns
            .Include(tr => tr.TestCase)
            .OrderByDescending(tr => tr.ExecutedDate)
            .Take(count)
            .ToListAsync();

    public async Task<int> SaveChangesAsync() =>
        await _context.SaveChangesAsync();
}
