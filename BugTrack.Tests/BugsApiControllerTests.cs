using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using BugTrack.Controllers.API;
using BugTrack.Data;
using BugTrack.Models;
using BugTrack.Models.Enums;
using BugTrack.Repositories;
using BugTrack.Services;
using BugTrack.ViewModels;

namespace BugTrack.Tests;

public class BugsApiControllerTests
{
    private static ApplicationDbContext CreateContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;
        return new ApplicationDbContext(options);
    }

    private static BugsApiController CreateController(ApplicationDbContext context)
    {
        var bugRepository = new BugRepository(context);
        var statusService = new BugStatusService();
        var controller = new BugsApiController(bugRepository, statusService);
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
    public async Task GetBugs_ReturnsPagedResults()
    {
        // Arrange
        var context = CreateContext("ApiBugsPage");
        for (int i = 1; i <= 25; i++)
        {
            context.Bugs.Add(new Bug
            {
                Title = $"Bug {i}",
                Status = BugStatus.New,
                Priority = BugPriority.Medium,
                Severity = BugSeverity.Minor,
                CreatedDate = DateTime.UtcNow.AddMinutes(-i)
            });
        }
        await context.SaveChangesAsync();

        var controller = CreateController(context);

        // Act
        var result = await controller.GetBugs(page: 1, pageSize: 10);
        var response = UnwrapOk<PagedApiResponse<List<BugDto>>>(result);

        // Assert
        Assert.Equal(10, response.Data!.Count);
        Assert.Equal(25, response.TotalCount);
        Assert.Equal(3, response.TotalPages);
        Assert.Equal(1, response.Page);
    }

    [Fact]
    public async Task GetBug_ExistingId_ReturnsBug()
    {
        // Arrange
        var context = CreateContext("ApiBugGet");
        var bug = new Bug
        {
            Title = "API test bug",
            Status = BugStatus.New,
            Priority = BugPriority.High,
            Severity = BugSeverity.Major,
            CreatedDate = DateTime.UtcNow
        };
        context.Bugs.Add(bug);
        await context.SaveChangesAsync();

        var controller = CreateController(context);

        // Act
        var result = await controller.GetBug(bug.Id);
        var response = UnwrapOk<ApiResponse<BugDto>>(result);

        // Assert
        Assert.NotNull(response.Data);
        Assert.Equal("API test bug", response.Data.Title);
    }

    [Fact]
    public async Task GetBug_NonExistentId_ReturnsNotFound()
    {
        // Arrange
        var context = CreateContext("ApiBugGetNotFound");
        await context.SaveChangesAsync();

        var controller = CreateController(context);

        // Act
        var result = await controller.GetBug(999);

        // Assert
        Assert.IsType<NotFoundObjectResult>(result.Result);
    }

    [Fact]
    public async Task CreateBug_ValidDto_CreatesBug()
    {
        // Arrange
        var context = CreateContext("ApiBugCreate");
        var controller = CreateController(context);

        var dto = new CreateBugDto
        {
            Title = "New API bug",
            Description = "Created via API",
            Severity = BugSeverity.Minor,
            Priority = BugPriority.Low
        };

        // Act
        var result = await controller.CreateBug(dto);
        var createdResult = Assert.IsType<CreatedAtActionResult>(result.Result);
        var response = Assert.IsType<ApiResponse<BugDto>>(createdResult.Value);

        // Assert
        Assert.NotNull(response.Data);
        Assert.Equal("New API bug", response.Data.Title);
        Assert.Equal(BugStatus.New, response.Data.Status);

        var savedBug = await context.Bugs.FindAsync(response.Data.Id);
        Assert.NotNull(savedBug);
        Assert.Equal("New API bug", savedBug.Title);
    }

    [Fact]
    public async Task UpdateStatus_ValidTransition_UpdatesBug()
    {
        // Arrange
        var context = CreateContext("ApiBugUpdateStatus");
        var bug = new Bug
        {
            Title = "Status transition test",
            Status = BugStatus.New,
            Priority = BugPriority.Medium,
            Severity = BugSeverity.Minor,
            CreatedDate = DateTime.UtcNow
        };
        context.Bugs.Add(bug);
        await context.SaveChangesAsync();

        var controller = CreateController(context);

        // Act
        var result = await controller.UpdateStatus(bug.Id, new UpdateBugStatusDto { Status = BugStatus.InProgress });
        var response = UnwrapOk<ApiResponse<BugDto>>(result);

        // Assert
        Assert.Equal(BugStatus.InProgress, response.Data!.Status);
    }

    [Fact]
    public async Task UpdateStatus_InvalidTransition_ReturnsBadRequest()
    {
        // Arrange
        var context = CreateContext("ApiBugUpdateStatusInvalid");
        var bug = new Bug
        {
            Title = "Invalid transition test",
            Status = BugStatus.New,
            Priority = BugPriority.Medium,
            Severity = BugSeverity.Minor,
            CreatedDate = DateTime.UtcNow
        };
        context.Bugs.Add(bug);
        await context.SaveChangesAsync();

        var controller = CreateController(context);

        // Act: New -> Fixed is illegal
        var result = await controller.UpdateStatus(bug.Id, new UpdateBugStatusDto { Status = BugStatus.Fixed });

        // Assert
        Assert.IsType<BadRequestObjectResult>(result.Result);
    }

    [Fact]
    public async Task DeleteBug_WithoutLinkedRuns_DeletesBug()
    {
        // Arrange
        var context = CreateContext("ApiBugDelete");
        var bug = new Bug
        {
            Title = "Delete via API",
            Status = BugStatus.New,
            Priority = BugPriority.Medium,
            Severity = BugSeverity.Minor,
            CreatedDate = DateTime.UtcNow
        };
        context.Bugs.Add(bug);
        await context.SaveChangesAsync();

        var controller = CreateController(context);

        // Act
        var result = await controller.DeleteBug(bug.Id);
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponse<object>>(okResult.Value);

        // Assert
        Assert.True(response.Success);

        var gone = await context.Bugs.FindAsync(bug.Id);
        Assert.Null(gone);
    }

    [Fact]
    public async Task DeleteBug_WithLinkedRuns_ReturnsBadRequest()
    {
        // Arrange
        var context = CreateContext("ApiBugDeleteWithRuns");
        var bug = new Bug
        {
            Title = "Linked bug",
            Status = BugStatus.New,
            Priority = BugPriority.Critical,
            Severity = BugSeverity.Blocker,
            CreatedDate = DateTime.UtcNow
        };
        context.Bugs.Add(bug);
        await context.SaveChangesAsync();

        var testRun = new TestRun
        {
            TestCaseId = 1,
            ExecutedDate = DateTime.UtcNow,
            ExecutedBy = "QA",
            Result = TestResult.Fail,
            LinkedBugId = bug.Id
        };
        context.TestRuns.Add(testRun);
        await context.SaveChangesAsync();

        var controller = CreateController(context);

        // Act
        var result = await controller.DeleteBug(bug.Id);
        var badRequest = Assert.IsType<BadRequestObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponse<object>>(badRequest.Value);

        // Assert
        Assert.False(response.Success);
    }
}
