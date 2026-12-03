using BugTrack.Models;

namespace BugTrack.Repositories;

public interface IBugCommentRepository
{
    Task<List<BugComment>> GetByBugIdAsync(int bugId);

    Task<BugComment?> GetByIdAsync(int id);

    Task AddAsync(BugComment comment);

    Task DeleteAsync(BugComment comment);

    Task<int> SaveChangesAsync();
}
