using BugTrack.Data;
using BugTrack.Models;
using Microsoft.EntityFrameworkCore;

namespace BugTrack.Repositories;

public class BugCommentRepository : IBugCommentRepository
{
    private readonly ApplicationDbContext _context;

    public BugCommentRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<BugComment>> GetByBugIdAsync(int bugId) =>
        await _context.BugComments
            .Where(bc => bc.BugId == bugId)
            .OrderByDescending(bc => bc.CreatedAt)
            .ToListAsync();

    public async Task<BugComment?> GetByIdAsync(int id) =>
        await _context.BugComments
            .Include(bc => bc.Bug)
            .FirstOrDefaultAsync(bc => bc.Id == id);

    public async Task AddAsync(BugComment comment)
    {
        _context.BugComments.Add(comment);
    }

    public async Task DeleteAsync(BugComment comment)
    {
        _context.BugComments.Remove(comment);
    }

    public async Task<int> SaveChangesAsync() =>
        await _context.SaveChangesAsync();
}
