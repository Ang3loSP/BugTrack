using Microsoft.AspNetCore.Mvc;
using BugTrack.Models;
using BugTrack.Models.Enums;
using BugTrack.Repositories;
using BugTrack.ViewModels;

namespace BugTrack.Controllers.API;

[ApiController]
[Route("api/[controller]")]
public class TestCasesApiController : ControllerBase
{
    private readonly ITestCaseRepository _testCaseRepository;

    public TestCasesApiController(ITestCaseRepository testCaseRepository)
    {
        _testCaseRepository = testCaseRepository;
    }

    [HttpGet]
    public async Task<ActionResult<PagedApiResponse<List<TestCaseDto>>>> GetTestCases(
        string? module = null,
        TestPriority? priority = null,
        string? searchTerm = null,
        int page = 1,
        int pageSize = 20,
        string sortBy = "CreatedDate",
        string sortDir = "desc")
    {
        if (page < 1) page = 1;
        pageSize = Math.Clamp(pageSize, 1, 100);

        var testCases = await _testCaseRepository.GetAllAsync(
            module, priority, searchTerm, sortBy, sortDir, page, pageSize);

        var totalCount = await _testCaseRepository.CountAsync(module, priority, searchTerm);

        var dtos = testCases.Select(MapToDto).ToList();

        return Ok(new PagedApiResponse<List<TestCaseDto>>
        {
            Data = dtos,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount,
            TotalPages = (int)Math.Ceiling(totalCount / (double)pageSize)
        });
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<ApiResponse<TestCaseDto>>> GetTestCase(int id)
    {
        var testCase = await _testCaseRepository.GetByIdAsync(id);
        if (testCase == null)
            return NotFound(new ApiResponse<TestCaseDto> { Success = false, Error = "Test case not found." });

        return Ok(new ApiResponse<TestCaseDto> { Data = MapToDto(testCase) });
    }

    [HttpPost]
    public async Task<ActionResult<ApiResponse<TestCaseDto>>> CreateTestCase(CreateTestCaseDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(new ApiResponse<TestCaseDto> { Success = false, Error = "Invalid input." });

        var testCase = new TestCase
        {
            Title = dto.Title,
            Module = dto.Module,
            Preconditions = dto.Preconditions,
            Steps = dto.Steps,
            ExpectedResult = dto.ExpectedResult,
            Priority = dto.Priority,
            CreatedDate = DateTime.UtcNow
        };

        await _testCaseRepository.AddAsync(testCase);
        await _testCaseRepository.SaveChangesAsync();

        return CreatedAtAction(nameof(GetTestCase), new { id = testCase.Id },
            new ApiResponse<TestCaseDto> { Data = MapToDto(testCase) });
    }

    [HttpPut("{id}")]
    public async Task<ActionResult<ApiResponse<TestCaseDto>>> UpdateTestCase(int id, CreateTestCaseDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(new ApiResponse<TestCaseDto> { Success = false, Error = "Invalid input." });

        var testCase = await _testCaseRepository.GetByIdAsync(id);
        if (testCase == null)
            return NotFound(new ApiResponse<TestCaseDto> { Success = false, Error = "Test case not found." });

        testCase.Title = dto.Title;
        testCase.Module = dto.Module;
        testCase.Preconditions = dto.Preconditions;
        testCase.Steps = dto.Steps;
        testCase.ExpectedResult = dto.ExpectedResult;
        testCase.Priority = dto.Priority;
        testCase.UpdatedDate = DateTime.UtcNow;

        await _testCaseRepository.UpdateAsync(testCase);
        await _testCaseRepository.SaveChangesAsync();

        return Ok(new ApiResponse<TestCaseDto> { Data = MapToDto(testCase) });
    }

    [HttpDelete("{id}")]
    public async Task<ActionResult<ApiResponse<object>>> DeleteTestCase(int id)
    {
        var testCase = await _testCaseRepository.GetByIdAsync(id);
        if (testCase == null)
            return NotFound(new ApiResponse<object> { Success = false, Error = "Test case not found." });

        var runCount = await _testCaseRepository.TestRunCountAsync(id);
        if (runCount > 0)
        {
            return BadRequest(new ApiResponse<object>
            {
                Success = false,
                Error = "This test case has execution history and cannot be deleted."
            });
        }

        await _testCaseRepository.DeleteAsync(testCase);
        await _testCaseRepository.SaveChangesAsync();

        return Ok(new ApiResponse<object> { Success = true });
    }

    private static TestCaseDto MapToDto(TestCase testCase) => new()
    {
        Id = testCase.Id,
        Title = testCase.Title,
        Module = testCase.Module,
        Preconditions = testCase.Preconditions,
        Steps = testCase.Steps,
        ExpectedResult = testCase.ExpectedResult,
        Priority = testCase.Priority,
        CreatedDate = testCase.CreatedDate,
        TestRunCount = testCase.TestRuns?.Count ?? 0
    };
}
