using BugTrack.Models;
using BugTrack.Models.Enums;

namespace BugTrack.Repositories;

public interface IBugRepository
{
    Task<List<Bug>> GetAllAsync(
        BugStatus? status = null,
        BugPriority? priority = null,
        BugSeverity? severity = null,
        string? searchTerm = null,
        string? sortBy = null,
        string? sortDir = null,
        int page = 1,
        int pageSize = 20);

    Task<int> CountAsync(
        BugStatus? status = null,
        BugPriority? priority = null,
        BugSeverity? severity = null,
        string? searchTerm = null);

    Task<Bug?> GetByIdAsync(int id);

    Task AddAsync(Bug bug);

    Task UpdateAsync(Bug bug);

    Task DeleteAsync(Bug bug);

    Task<bool> HasLinkedTestRunsAsync(int bugId);

    Task<int> CountOpenAsync();

    Task<Dictionary<BugStatus, int>> GetCountsByStatusAsync();

    Task<Dictionary<BugPriority, int>> GetCountsByPriorityAsync();

    Task<Dictionary<BugStatus, List<Bug>>> GetAllGroupedByStatusAsync();

    Task<List<Bug>> GetRecentAsync(int count);

    Task<int> SaveChangesAsync();
}
