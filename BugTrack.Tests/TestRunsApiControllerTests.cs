using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using BugTrack.Controllers.API;
using BugTrack.Data;
using BugTrack.Models;
using BugTrack.Models.Enums;
using BugTrack.Repositories;
using BugTrack.ViewModels;

namespace BugTrack.Tests;

public class TestRunsApiControllerTests
{
    private static ApplicationDbContext CreateContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(dbName)
            .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        return new ApplicationDbContext(options);
    }

    private static TestRunsApiController CreateController(ApplicationDbContext context)
    {
        var testRunRepository = new TestRunRepository(context);
        var testCaseRepository = new TestCaseRepository(context);
        var bugRepository = new BugRepository(context);
        var controller = new TestRunsApiController(
            testRunRepository, testCaseRepository, bugRepository, context);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext()
        };
        return controller;
    }

    private static TValue UnwrapOk<TValue>(ActionResult<TValue> result)
    {
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        return Assert.IsType<TValue>(okResult.Value);
    }

    [Fact]
    public async Task GetTestRuns_ReturnsPagedResults()
    {
        // Arrange
        var context = CreateContext("ApiTrPage");
        var tc = new TestCase
        {
            Title = "Parent test case",
            Module = "Auth",
            Priority = TestPriority.Medium,
            Steps = "Steps",
            ExpectedResult = "Expected",
            CreatedDate = DateTime.UtcNow
        };
        context.TestCases.Add(tc);
        await context.SaveChangesAsync();

        for (int i = 1; i <= 25; i++)
        {
            context.TestRuns.Add(new TestRun
            {
                TestCaseId = tc.Id,
                ExecutedDate = DateTime.UtcNow.AddMinutes(-i),
                ExecutedBy = "QA",
                Result = TestResult.Pass
            });
        }
        await context.SaveChangesAsync();

        var controller = CreateController(context);

        // Act
        var result = await controller.GetTestRuns(page: 1, pageSize: 10);
        var response = UnwrapOk<PagedApiResponse<List<TestRunDto>>>(result);

        // Assert
        Assert.Equal(10, response.Data!.Count);
        Assert.Equal(25, response.TotalCount);
        Assert.Equal(3, response.TotalPages);
    }

    [Fact]
    public async Task GetTestRun_ExistingId_ReturnsTestRun()
    {
        // Arrange
        var context = CreateContext("ApiTrGet");
        var tc = new TestCase
        {
            Title = "Parent",
            Module = "Auth",
            Priority = TestPriority.Medium,
            Steps = "Steps",
            ExpectedResult = "Expected",
            CreatedDate = DateTime.UtcNow
        };
        context.TestCases.Add(tc);
        await context.SaveChangesAsync();

        var tr = new TestRun
        {
            TestCaseId = tc.Id,
            ExecutedDate = DateTime.UtcNow,
            ExecutedBy = "QA",
            Result = TestResult.Pass
        };
        context.TestRuns.Add(tr);
        await context.SaveChangesAsync();

        var controller = CreateController(context);

        // Act
        var result = await controller.GetTestRun(tr.Id);
        var response = UnwrapOk<ApiResponse<TestRunDto>>(result);

        // Assert
        Assert.NotNull(response.Data);
        Assert.Equal("Parent", response.Data.TestCaseTitle);
        Assert.Equal(TestResult.Pass, response.Data.Result);
    }

    [Fact]
    public async Task GetTestRun_NonExistentId_ReturnsNotFound()
    {
        // Arrange
        var context = CreateContext("ApiTrGetNotFound");
        await context.SaveChangesAsync();

        var controller = CreateController(context);

        // Act
        var result = await controller.GetTestRun(999);

        // Assert
        Assert.IsType<NotFoundObjectResult>(result.Result);
    }

    [Fact]
    public async Task CreateTestRun_ValidDto_CreatesTestRun()
    {
        // Arrange
        var context = CreateContext("ApiTrCreate");
        var tc = new TestCase
        {
            Title = "Parent",
            Module = "Auth",
            Priority = TestPriority.Medium,
            Steps = "Steps",
            ExpectedResult = "Expected",
            CreatedDate = DateTime.UtcNow
        };
        context.TestCases.Add(tc);
        await context.SaveChangesAsync();

        var controller = CreateController(context);

        var dto = new CreateTestRunDto
        {
            TestCaseId = tc.Id,
            ExecutedBy = "QA Tester",
            Result = TestResult.Pass,
            ActualResult = "All good",
            Notes = "Passed on Chrome"
        };

        // Act
        var result = await controller.CreateTestRun(dto);
        var createdResult = Assert.IsType<CreatedAtActionResult>(result.Result);
        var response = Assert.IsType<ApiResponse<TestRunDto>>(createdResult.Value);

        // Assert
        Assert.NotNull(response.Data);
        Assert.Equal(tc.Id, response.Data.TestCaseId);
        Assert.Equal(TestResult.Pass, response.Data.Result);
        Assert.Equal("QA Tester", response.Data.ExecutedBy);

        var saved = await context.TestRuns.FindAsync(response.Data.Id);
        Assert.NotNull(saved);
        Assert.Equal("All good", saved.ActualResult);
    }

    [Fact]
    public async Task CreateTestRun_FailWithBug_CreatesBugAndLinks()
    {
        // Arrange
        var context = CreateContext("ApiTrCreateBug");
        var tc = new TestCase
        {
            Title = "Parent",
            Module = "Auth",
            Priority = TestPriority.Medium,
            Steps = "Steps",
            ExpectedResult = "Expected",
            CreatedDate = DateTime.UtcNow
        };
        context.TestCases.Add(tc);
        await context.SaveChangesAsync();

        var controller = CreateController(context);

        var dto = new CreateTestRunDto
        {
            TestCaseId = tc.Id,
            ExecutedBy = "QA Tester",
            Result = TestResult.Fail,
            ActualResult = "Login failed",
            Notes = "Failed on Chrome 120",
            CreateBugFromFailure = true,
            BugTitle = "Login button broken",
            BugDescription = "Button does not respond to clicks",
            BugSeverity = BugSeverity.Major,
            BugPriority = BugPriority.High
        };

        // Act
        var result = await controller.CreateTestRun(dto);
        var createdResult = Assert.IsType<CreatedAtActionResult>(result.Result);
        var response = Assert.IsType<ApiResponse<TestRunDto>>(createdResult.Value);

        // Assert
        Assert.NotNull(response.Data);
        Assert.NotNull(response.Data.LinkedBugId);

        var bug = await context.Bugs.FindAsync(response.Data.LinkedBugId);
        Assert.NotNull(bug);
        Assert.Equal("Login button broken", bug.Title);
        Assert.Equal(BugStatus.New, bug.Status);

        // Verify back-link from bug to test run
        var updatedRun = await context.TestRuns.FindAsync(response.Data.Id);
        Assert.NotNull(updatedRun);
        Assert.Equal(updatedRun.Id, bug.LinkedTestRunId);
    }

    [Fact]
    public async Task CreateTestRun_NonExistentTestCase_ReturnsNotFound()
    {
        // Arrange
        var context = CreateContext("ApiTrCreateNotFound");
        await context.SaveChangesAsync();

        var controller = CreateController(context);

        var dto = new CreateTestRunDto
        {
            TestCaseId = 999,
            ExecutedBy = "QA",
            Result = TestResult.Pass
        };

        // Act
        var result = await controller.CreateTestRun(dto);
        var actionResult = Assert.IsType<ActionResult<ApiResponse<TestRunDto>>>(result);

        // Assert
        Assert.IsType<NotFoundObjectResult>(actionResult.Result);
    }
}
