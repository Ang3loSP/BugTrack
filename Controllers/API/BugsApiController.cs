using Microsoft.AspNetCore.Mvc;
using BugTrack.Models;
using BugTrack.Models.Enums;
using BugTrack.Repositories;
using BugTrack.Services;
using BugTrack.ViewModels;

namespace BugTrack.Controllers.API;

[ApiController]
[Route("api/[controller]")]
public class BugsApiController : ControllerBase
{
    private readonly IBugRepository _bugRepository;
    private readonly BugStatusService _statusService;

    public BugsApiController(IBugRepository bugRepository, BugStatusService statusService)
    {
        _bugRepository = bugRepository;
        _statusService = statusService;
    }

    [HttpGet]
    public async Task<ActionResult<PagedApiResponse<List<BugDto>>>> GetBugs(
        BugStatus? status = null,
        BugPriority? priority = null,
        BugSeverity? severity = null,
        string? searchTerm = null,
        int page = 1,
        int pageSize = 20,
        string sortBy = "CreatedDate",
        string sortDir = "desc")
    {
        if (page < 1) page = 1;
        pageSize = Math.Clamp(pageSize, 1, 100);

        var bugs = await _bugRepository.GetAllAsync(
            status, priority, severity, searchTerm, sortBy, sortDir, page, pageSize);

        var totalCount = await _bugRepository.CountAsync(status, priority, severity, searchTerm);

        var dtos = bugs.Select(MapToDto).ToList();

        return Ok(new PagedApiResponse<List<BugDto>>
        {
            Data = dtos,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount,
            TotalPages = (int)Math.Ceiling(totalCount / (double)pageSize)
        });
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<ApiResponse<BugDto>>> GetBug(int id)
    {
        var bug = await _bugRepository.GetByIdAsync(id);
        if (bug == null)
            return NotFound(new ApiResponse<BugDto> { Success = false, Error = "Bug not found." });

        return Ok(new ApiResponse<BugDto> { Data = MapToDto(bug) });
    }

    [HttpPost]
    public async Task<ActionResult<ApiResponse<BugDto>>> CreateBug(CreateBugDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(new ApiResponse<BugDto> { Success = false, Error = "Invalid input." });

        var bug = new Bug
        {
            Title = dto.Title,
            Description = dto.Description ?? string.Empty,
            StepsToReproduce = dto.StepsToReproduce,
            Severity = dto.Severity,
            Priority = dto.Priority,
            Status = BugStatus.New,
            AssignedTo = dto.AssignedTo,
            CreatedDate = DateTime.UtcNow
        };

        await _bugRepository.AddAsync(bug);
        await _bugRepository.SaveChangesAsync();

        return CreatedAtAction(nameof(GetBug), new { id = bug.Id },
            new ApiResponse<BugDto> { Data = MapToDto(bug) });
    }

    [HttpPut("{id}/status")]
    public async Task<ActionResult<ApiResponse<BugDto>>> UpdateStatus(int id, UpdateBugStatusDto dto)
    {
        var bug = await _bugRepository.GetByIdAsync(id);
        if (bug == null)
            return NotFound(new ApiResponse<BugDto> { Success = false, Error = "Bug not found." });

        if (!_statusService.CanTransition(bug.Status, dto.Status))
        {
            return BadRequest(new ApiResponse<BugDto>
            {
                Success = false,
                Error = $"Cannot change status from {bug.Status} to {dto.Status}."
            });
        }

        bug.Status = dto.Status;
        bug.UpdatedDate = DateTime.UtcNow;
        await _bugRepository.UpdateAsync(bug);
        await _bugRepository.SaveChangesAsync();

        return Ok(new ApiResponse<BugDto> { Data = MapToDto(bug) });
    }

    [HttpDelete("{id}")]
    public async Task<ActionResult<ApiResponse<object>>> DeleteBug(int id)
    {
        var bug = await _bugRepository.GetByIdAsync(id);
        if (bug == null)
            return NotFound(new ApiResponse<object> { Success = false, Error = "Bug not found." });

        var hasLinkedRuns = await _bugRepository.HasLinkedTestRunsAsync(id);
        if (hasLinkedRuns)
        {
            return BadRequest(new ApiResponse<object>
            {
                Success = false,
                Error = "This bug is linked to test run(s) and cannot be deleted."
            });
        }

        await _bugRepository.DeleteAsync(bug);
        await _bugRepository.SaveChangesAsync();

        return Ok(new ApiResponse<object> { Success = true });
    }

    private static BugDto MapToDto(Bug bug) => new()
    {
        Id = bug.Id,
        Title = bug.Title,
        Description = bug.Description,
        StepsToReproduce = bug.StepsToReproduce,
        Severity = bug.Severity,
        Priority = bug.Priority,
        Status = bug.Status,
        CreatedDate = bug.CreatedDate,
        UpdatedDate = bug.UpdatedDate,
        AssignedTo = bug.AssignedTo,
        LinkedTestRunId = bug.LinkedTestRunId
    };
}
