using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using BugTrack.Data;
using BugTrack.Models;
using BugTrack.Models.Enums;
using BugTrack.Repositories;
using BugTrack.ViewModels;

namespace BugTrack.Controllers.API;

[ApiController]
[Route("api/[controller]")]
public class TestRunsApiController : ControllerBase
{
    private readonly ITestRunRepository _testRunRepository;
    private readonly ITestCaseRepository _testCaseRepository;
    private readonly IBugRepository _bugRepository;
    private readonly ApplicationDbContext _context;

    public TestRunsApiController(
        ITestRunRepository testRunRepository,
        ITestCaseRepository testCaseRepository,
        IBugRepository bugRepository,
        ApplicationDbContext context)
    {
        _testRunRepository = testRunRepository;
        _testCaseRepository = testCaseRepository;
        _bugRepository = bugRepository;
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<PagedApiResponse<List<TestRunDto>>>> GetTestRuns(
        int? testCaseId = null,
        int page = 1,
        int pageSize = 20,
        string sortBy = "ExecutedDate",
        string sortDir = "desc")
    {
        if (page < 1) page = 1;
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = _context.TestRuns.Include(tr => tr.TestCase).AsQueryable();

        if (testCaseId.HasValue)
            query = query.Where(tr => tr.TestCaseId == testCaseId.Value);

        var totalCount = await query.CountAsync();

        query = sortDir.Equals("asc", StringComparison.OrdinalIgnoreCase)
            ? query.OrderBy(tr => EF.Property<object>(tr, sortBy ?? "ExecutedDate"))
            : query.OrderByDescending(tr => EF.Property<object>(tr, sortBy ?? "ExecutedDate"));

        var testRuns = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

        var dtos = testRuns.Select(MapToDto).ToList();

        return Ok(new PagedApiResponse<List<TestRunDto>>
        {
            Data = dtos,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount,
            TotalPages = (int)Math.Ceiling(totalCount / (double)pageSize)
        });
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<ApiResponse<TestRunDto>>> GetTestRun(int id)
    {
        var testRun = await _testRunRepository.GetByIdAsync(id);
        if (testRun == null)
            return NotFound(new ApiResponse<TestRunDto> { Success = false, Error = "Test run not found." });

        return Ok(new ApiResponse<TestRunDto> { Data = MapToDto(testRun) });
    }

    [HttpPost]
    public async Task<ActionResult<ApiResponse<TestRunDto>>> CreateTestRun(CreateTestRunDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(new ApiResponse<TestRunDto> { Success = false, Error = "Invalid input." });

        var testCase = await _testCaseRepository.GetByIdAsync(dto.TestCaseId);
        if (testCase == null)
            return NotFound(new ApiResponse<TestRunDto> { Success = false, Error = "Test case not found." });

        await using var transaction = await _context.Database.BeginTransactionAsync();

        try
        {
            var testRun = new TestRun
            {
                TestCaseId = dto.TestCaseId,
                ExecutedDate = DateTime.UtcNow,
                ExecutedBy = dto.ExecutedBy,
                ActualResult = dto.ActualResult,
                Result = dto.Result,
                Notes = dto.Notes
            };

            if (dto.Result == TestResult.Fail && dto.CreateBugFromFailure)
            {
                var bug = new Bug
                {
                    Title = dto.BugTitle ?? $"Bug from failed test: {testCase.Title}",
                    Description = dto.BugDescription ?? "Bug found during test execution via API.",
                    StepsToReproduce = dto.StepsToReproduce ?? string.Empty,
                    Severity = dto.BugSeverity,
                    Priority = dto.BugPriority,
                    Status = BugStatus.New,
                    CreatedDate = DateTime.UtcNow
                };

                await _bugRepository.AddAsync(bug);
                await _bugRepository.SaveChangesAsync();

                testRun.LinkedBugId = bug.Id;
            }

            await _testRunRepository.AddAsync(testRun);
            await _testRunRepository.SaveChangesAsync();

            if (testRun.LinkedBugId.HasValue)
            {
                var bug = await _bugRepository.GetByIdAsync(testRun.LinkedBugId.Value);
                if (bug != null)
                {
                    bug.LinkedTestRunId = testRun.Id;
                    await _bugRepository.UpdateAsync(bug);
                    await _bugRepository.SaveChangesAsync();
                }
            }

            await transaction.CommitAsync();

            var createdRun = await _testRunRepository.GetByIdAsync(testRun.Id);
            return CreatedAtAction(nameof(GetTestRun), new { id = testRun.Id },
                new ApiResponse<TestRunDto> { Data = MapToDto(createdRun!) });
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    private static TestRunDto MapToDto(TestRun testRun) => new()
    {
        Id = testRun.Id,
        TestCaseId = testRun.TestCaseId,
        TestCaseTitle = testRun.TestCase?.Title,
        ExecutedDate = testRun.ExecutedDate,
        ExecutedBy = testRun.ExecutedBy,
        ActualResult = testRun.ActualResult,
        Result = testRun.Result,
        Notes = testRun.Notes,
        LinkedBugId = testRun.LinkedBugId
    };
}
