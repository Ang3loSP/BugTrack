using BugTrack.Data;
using BugTrack.Models;
using BugTrack.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace BugTrack.Repositories;

public class BugRepository : IBugRepository
{
    private readonly ApplicationDbContext _context;

    public BugRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<Bug>> GetAllAsync(
        BugStatus? status = null,
        BugPriority? priority = null,
        BugSeverity? severity = null,
        string? searchTerm = null,
        string? sortBy = null,
        string? sortDir = null,
        int page = 1,
        int pageSize = 20)
    {
        var query = _context.Bugs.AsQueryable();

        if (status.HasValue)
            query = query.Where(b => b.Status == status.Value);

        if (priority.HasValue)
            query = query.Where(b => b.Priority == priority.Value);

        if (severity.HasValue)
            query = query.Where(b => b.Severity == severity.Value);

        if (!string.IsNullOrEmpty(searchTerm))
        {
            query = query.Where(b => b.Title.Contains(searchTerm) ||
                                     b.Description.Contains(searchTerm));
        }

        query = (sortDir ?? "desc").Equals("asc", StringComparison.OrdinalIgnoreCase)
            ? query.OrderBy(b => EF.Property<object>(b, sortBy ?? "CreatedDate"))
            : query.OrderByDescending(b => EF.Property<object>(b, sortBy ?? "CreatedDate"));

        if (page < 1) page = 1;
        pageSize = Math.Clamp(pageSize, 1, 100);

        return await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
    }

    public async Task<int> CountAsync(
        BugStatus? status = null,
        BugPriority? priority = null,
        BugSeverity? severity = null,
        string? searchTerm = null)
    {
        var query = _context.Bugs.AsQueryable();

        if (status.HasValue)
            query = query.Where(b => b.Status == status.Value);

        if (priority.HasValue)
            query = query.Where(b => b.Priority == priority.Value);

        if (severity.HasValue)
            query = query.Where(b => b.Severity == severity.Value);

        if (!string.IsNullOrEmpty(searchTerm))
        {
            query = query.Where(b => b.Title.Contains(searchTerm) ||
                                     b.Description.Contains(searchTerm));
        }

        return await query.CountAsync();
    }

    public async Task<Bug?> GetByIdAsync(int id) =>
        await _context.Bugs
            .Include(b => b.LinkedTestRun).ThenInclude(tr => tr!.TestCase)
            .Include(b => b.Comments)
            .FirstOrDefaultAsync(b => b.Id == id);

    public async Task AddAsync(Bug bug)
    {
        _context.Bugs.Add(bug);
    }

    public async Task UpdateAsync(Bug bug)
    {
        _context.Bugs.Update(bug);
    }

    public async Task DeleteAsync(Bug bug)
    {
        _context.Bugs.Remove(bug);
    }

    public async Task<bool> HasLinkedTestRunsAsync(int bugId) =>
        await _context.TestRuns.AnyAsync(tr => tr.LinkedBugId == bugId);

    public async Task<int> CountOpenAsync() =>
        await _context.Bugs.CountAsync(b => b.Status != BugStatus.Closed);

    public async Task<Dictionary<BugStatus, int>> GetCountsByStatusAsync() =>
        await _context.Bugs
            .GroupBy(b => b.Status)
            .ToDictionaryAsync(g => g.Key, g => g.Count());

    public async Task<Dictionary<BugPriority, int>> GetCountsByPriorityAsync() =>
        await _context.Bugs
            .GroupBy(b => b.Priority)
            .ToDictionaryAsync(g => g.Key, g => g.Count());

    public async Task<Dictionary<BugStatus, List<Bug>>> GetAllGroupedByStatusAsync()
    {
        var bugs = await _context.Bugs
            .OrderBy(b => b.Status)
            .ThenByDescending(b => b.CreatedDate)
            .ToListAsync();

        return bugs.GroupBy(b => b.Status)
            .ToDictionary(g => g.Key, g => g.ToList());
    }

    public async Task<List<Bug>> GetRecentAsync(int count) =>
        await _context.Bugs
            .OrderByDescending(b => b.CreatedDate)
            .Take(count)
            .ToListAsync();

    public async Task<int> SaveChangesAsync() =>
        await _context.SaveChangesAsync();
}
