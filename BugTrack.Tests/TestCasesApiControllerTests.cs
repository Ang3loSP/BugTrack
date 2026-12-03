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

public class TestCasesApiControllerTests
{
    private static ApplicationDbContext CreateContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;
        return new ApplicationDbContext(options);
    }

    private static TestCasesApiController CreateController(ApplicationDbContext context)
    {
        var testCaseRepository = new TestCaseRepository(context);
        var controller = new TestCasesApiController(testCaseRepository);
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
    public async Task GetTestCases_ReturnsPagedResults()
    {
        // Arrange
        var context = CreateContext("ApiTcPage");
        for (int i = 1; i <= 25; i++)
        {
            context.TestCases.Add(new TestCase
            {
                Title = $"Test Case {i}",
                Module = "Auth",
                Priority = TestPriority.Medium,
                Steps = "Step 1",
                ExpectedResult = "Expected",
                CreatedDate = DateTime.UtcNow.AddMinutes(-i)
            });
        }
        await context.SaveChangesAsync();

        var controller = CreateController(context);

        // Act
        var result = await controller.GetTestCases(page: 1, pageSize: 10);
        var response = UnwrapOk<PagedApiResponse<List<TestCaseDto>>>(result);

        // Assert
        Assert.Equal(10, response.Data!.Count);
        Assert.Equal(25, response.TotalCount);
        Assert.Equal(3, response.TotalPages);
    }

    [Fact]
    public async Task GetTestCase_ExistingId_ReturnsTestCase()
    {
        // Arrange
        var context = CreateContext("ApiTcGet");
        var tc = new TestCase
        {
            Title = "API test case",
            Module = "Auth",
            Priority = TestPriority.High,
            Steps = "Steps",
            ExpectedResult = "Expected",
            CreatedDate = DateTime.UtcNow
        };
        context.TestCases.Add(tc);
        await context.SaveChangesAsync();

        var controller = CreateController(context);

        // Act
        var result = await controller.GetTestCase(tc.Id);
        var response = UnwrapOk<ApiResponse<TestCaseDto>>(result);

        // Assert
        Assert.NotNull(response.Data);
        Assert.Equal("API test case", response.Data.Title);
    }

    [Fact]
    public async Task GetTestCase_NonExistentId_ReturnsNotFound()
    {
        // Arrange
        var context = CreateContext("ApiTcGetNotFound");
        await context.SaveChangesAsync();

        var controller = CreateController(context);

        // Act
        var result = await controller.GetTestCase(999);

        // Assert
        Assert.IsType<NotFoundObjectResult>(result.Result);
    }

    [Fact]
    public async Task CreateTestCase_ValidDto_CreatesTestCase()
    {
        // Arrange
        var context = CreateContext("ApiTcCreate");
        var controller = CreateController(context);

        var dto = new CreateTestCaseDto
        {
            Title = "New API test case",
            Module = "Auth",
            Priority = TestPriority.High,
            Steps = "1. Do something",
            ExpectedResult = "Something happens"
        };

        // Act
        var result = await controller.CreateTestCase(dto);
        var createdResult = Assert.IsType<CreatedAtActionResult>(result.Result);
        var response = Assert.IsType<ApiResponse<TestCaseDto>>(createdResult.Value);

        // Assert
        Assert.NotNull(response.Data);
        Assert.Equal("New API test case", response.Data.Title);
        Assert.Equal(TestPriority.High, response.Data.Priority);

        var saved = await context.TestCases.FindAsync(response.Data.Id);
        Assert.NotNull(saved);
        Assert.Equal("New API test case", saved.Title);
    }

    [Fact]
    public async Task UpdateTestCase_ValidDto_UpdatesTestCase()
    {
        // Arrange
        var context = CreateContext("ApiTcUpdate");
        var tc = new TestCase
        {
            Title = "Original title",
            Module = "Auth",
            Priority = TestPriority.Low,
            Steps = "Steps",
            ExpectedResult = "Expected",
            CreatedDate = DateTime.UtcNow
        };
        context.TestCases.Add(tc);
        await context.SaveChangesAsync();

        var controller = CreateController(context);

        var dto = new CreateTestCaseDto
        {
            Title = "Updated title",
            Module = "UI",
            Priority = TestPriority.High,
            Steps = "Updated steps",
            ExpectedResult = "Updated result"
        };

        // Act
        var result = await controller.UpdateTestCase(tc.Id, dto);
        var response = UnwrapOk<ApiResponse<TestCaseDto>>(result);

        // Assert
        Assert.Equal("Updated title", response.Data!.Title);
        Assert.Equal(TestPriority.High, response.Data.Priority);
    }

    [Fact]
    public async Task DeleteTestCase_WithoutRuns_DeletesTestCase()
    {
        // Arrange
        var context = CreateContext("ApiTcDelete");
        var tc = new TestCase
        {
            Title = "Delete via API",
            Module = "Auth",
            Priority = TestPriority.Medium,
            Steps = "Steps",
            ExpectedResult = "Expected",
            CreatedDate = DateTime.UtcNow
        };
        context.TestCases.Add(tc);
        await context.SaveChangesAsync();

        var controller = CreateController(context);

        // Act
        var result = await controller.DeleteTestCase(tc.Id);
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponse<object>>(okResult.Value);

        // Assert
        Assert.True(response.Success);

        var gone = await context.TestCases.FindAsync(tc.Id);
        Assert.Null(gone);
    }

    [Fact]
    public async Task DeleteTestCase_WithRuns_ReturnsBadRequest()
    {
        // Arrange
        var context = CreateContext("ApiTcDeleteWithRuns");
        var tc = new TestCase
        {
            Title = "Has runs",
            Module = "Auth",
            Priority = TestPriority.Medium,
            Steps = "Steps",
            ExpectedResult = "Expected",
            CreatedDate = DateTime.UtcNow
        };
        context.TestCases.Add(tc);
        await context.SaveChangesAsync();

        var run = new TestRun
        {
            TestCaseId = tc.Id,
            ExecutedDate = DateTime.UtcNow,
            ExecutedBy = "QA",
            Result = TestResult.Pass
        };
        context.TestRuns.Add(run);
        await context.SaveChangesAsync();

        var controller = CreateController(context);

        // Act
        var result = await controller.DeleteTestCase(tc.Id);
        var badRequest = Assert.IsType<BadRequestObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponse<object>>(badRequest.Value);

        // Assert
        Assert.False(response.Success);
    }
}
