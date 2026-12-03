using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using BugTrack.Controllers;
using BugTrack.Data;
using BugTrack.Models;
using BugTrack.Models.Enums;
using BugTrack.Repositories;
using BugTrack.ViewModels;
using Moq;

namespace BugTrack.Tests;

public class TestCasesControllerTests
{
    private static ApplicationDbContext CreateContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;
        return new ApplicationDbContext(options);
    }

    private static TestCasesController CreateController(ApplicationDbContext context)
    {
        var testCaseRepository = new TestCaseRepository(context);
        var testRunRepository = new TestRunRepository(context);
        var controller = new TestCasesController(testCaseRepository, testRunRepository);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext()
        };
        controller.TempData = new TempDataDictionary(
            controller.HttpContext,
            Mock.Of<ITempDataProvider>());
        return controller;
    }

    [Fact]
    public async Task Index_Pagination_ReturnsCorrectPageSize()
    {
        // Arrange
        var context = CreateContext("TcIndexPaginationSize");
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
        var result = await controller.Index(page: 1, pageSize: 10);
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<TestCaseListViewModel>(viewResult.Model);

        // Assert
        Assert.Equal(10, model.TestCases.Count);
        Assert.Equal(25, model.TotalCount);
        Assert.Equal(3, model.TotalPages);
        Assert.Equal(1, model.CurrentPage);
    }

    [Fact]
    public async Task Index_Pagination_SecondPageReturnsRemainingItems()
    {
        // Arrange
        var context = CreateContext("TcIndexPaginationPage2");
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
        var result = await controller.Index(page: 3, pageSize: 10);
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<TestCaseListViewModel>(viewResult.Model);

        // Assert
        Assert.Equal(5, model.TestCases.Count);
        Assert.Equal(3, model.CurrentPage);
    }

    [Fact]
    public async Task Index_SortAscending_OrdersByTitleAscending()
    {
        // Arrange
        var context = CreateContext("TcIndexSortAsc");
        context.TestCases.AddRange(new[]
        {
            new TestCase { Title = "Zebra test", Module = "Auth", Priority = TestPriority.Medium, Steps = "s", ExpectedResult = "e", CreatedDate = DateTime.UtcNow },
            new TestCase { Title = "Alpha test", Module = "Auth", Priority = TestPriority.Medium, Steps = "s", ExpectedResult = "e", CreatedDate = DateTime.UtcNow },
            new TestCase { Title = "Mango test", Module = "Auth", Priority = TestPriority.Medium, Steps = "s", ExpectedResult = "e", CreatedDate = DateTime.UtcNow }
        });
        await context.SaveChangesAsync();

        var controller = CreateController(context);

        // Act
        var result = await controller.Index(sortBy: "Title", sortDir: "asc");
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<TestCaseListViewModel>(viewResult.Model);

        // Assert
        var titles = model.TestCases.Select(tc => tc.Title).ToList();
        Assert.Equal(new[] { "Alpha test", "Mango test", "Zebra test" }, titles);
    }

    [Fact]
    public async Task Index_SortDescending_OrdersByTitleDescending()
    {
        // Arrange
        var context = CreateContext("TcIndexSortDesc");
        context.TestCases.AddRange(new[]
        {
            new TestCase { Title = "Alpha test", Module = "Auth", Priority = TestPriority.Medium, Steps = "s", ExpectedResult = "e", CreatedDate = DateTime.UtcNow },
            new TestCase { Title = "Mango test", Module = "Auth", Priority = TestPriority.Medium, Steps = "s", ExpectedResult = "e", CreatedDate = DateTime.UtcNow },
            new TestCase { Title = "Zebra test", Module = "Auth", Priority = TestPriority.Medium, Steps = "s", ExpectedResult = "e", CreatedDate = DateTime.UtcNow }
        });
        await context.SaveChangesAsync();

        var controller = CreateController(context);

        // Act
        var result = await controller.Index(sortBy: "Title", sortDir: "desc");
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<TestCaseListViewModel>(viewResult.Model);

        // Assert
        var titles = model.TestCases.Select(tc => tc.Title).ToList();
        Assert.Equal(new[] { "Zebra test", "Mango test", "Alpha test" }, titles);
    }
}
