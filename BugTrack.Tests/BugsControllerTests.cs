using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using System.Threading;
using System.Text.Json;
using BugTrack.Controllers;
using BugTrack.Data;
using BugTrack.Models;
using BugTrack.Models.Enums;
using BugTrack.Repositories;
using BugTrack.Services;
using BugTrack.ViewModels;

namespace BugTrack.Tests;

public class BugsControllerTests
{
    private static ApplicationDbContext CreateContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;
        return new ApplicationDbContext(options);
    }

    private static (BugsController Controller, Mock<INotificationService> Notification) CreateController(ApplicationDbContext context)
    {
        var bugRepository = new BugRepository(context);
        var commentRepository = new BugCommentRepository(context);
        var statusService = new BugStatusService();
        var notificationService = new Mock<INotificationService>();
        var logger = new Mock<ILogger<BugsController>>();
        var controller = new BugsController(bugRepository, commentRepository, statusService, notificationService.Object, logger.Object);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext()
        };
        controller.TempData = new TempDataDictionary(
            controller.HttpContext,
            Mock.Of<ITempDataProvider>());
        return (controller, notificationService);
    }

    [Fact]
    public async Task UpdateStatus_ValidTransition_UpdatesBugStatus()
    {
        // Arrange
        var context = CreateContext("UpdateStatusValid");
        var bug = new Bug
        {
            Title = "Login fails on Chrome",
            Status = BugStatus.New,
            Priority = BugPriority.High,
            Severity = BugSeverity.Major,
            CreatedDate = DateTime.UtcNow
        };
        context.Bugs.Add(bug);
        await context.SaveChangesAsync();

        var (controller, _) = CreateController(context);

        // Act
        var result = await controller.UpdateStatus(bug.Id, BugStatus.InProgress);

        // Assert
        var updated = await context.Bugs.FindAsync(bug.Id);
        Assert.Equal(BugStatus.InProgress, updated.Status);
        Assert.NotNull(updated.UpdatedDate);
        Assert.IsType<RedirectToActionResult>(result);
    }

    [Fact]
    public async Task UpdateStatus_InvalidTransition_DoesNotChangeStatus()
    {
        // Arrange
        var context = CreateContext("UpdateStatusInvalid");
        var bug = new Bug
        {
            Title = "Login fails on Chrome",
            Status = BugStatus.New,
            Priority = BugPriority.High,
            Severity = BugSeverity.Major,
            CreatedDate = DateTime.UtcNow
        };
        context.Bugs.Add(bug);
        await context.SaveChangesAsync();

        var (controller, _) = CreateController(context);

        // Act: New -> Fixed is illegal
        var result = await controller.UpdateStatus(bug.Id, BugStatus.Fixed);

        // Assert
        var unchanged = await context.Bugs.FindAsync(bug.Id);
        Assert.Equal(BugStatus.New, unchanged.Status);
        Assert.IsType<RedirectToActionResult>(result);
    }

    [Fact]
    public async Task UpdateStatus_NewToClosed_IsAllowed()
    {
        // Arrange
        var context = CreateContext("UpdateStatusNewToClosed");
        var bug = new Bug
        {
            Title = "Minor typo",
            Status = BugStatus.New,
            Priority = BugPriority.Low,
            Severity = BugSeverity.Trivial,
            CreatedDate = DateTime.UtcNow
        };
        context.Bugs.Add(bug);
        await context.SaveChangesAsync();

        var (controller, _) = CreateController(context);

        // Act
        var result = await controller.UpdateStatus(bug.Id, BugStatus.Closed);

        // Assert
        var updated = await context.Bugs.FindAsync(bug.Id);
        Assert.Equal(BugStatus.Closed, updated.Status);
    }

    [Fact]
    public async Task DeleteConfirmed_BugWithLinkedRun_DoesNotDelete()
    {
        // Arrange
        var context = CreateContext("DeleteWithLinkedRun");
        var bug = new Bug
        {
            Title = "Blocker bug",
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
            ExecutedBy = "QA Tester",
            Result = TestResult.Fail,
            LinkedBugId = bug.Id
        };
        context.TestRuns.Add(testRun);
        await context.SaveChangesAsync();

        var (controller, _) = CreateController(context);

        // Act
        var result = await controller.DeleteConfirmed(bug.Id);

        // Assert: bug should still exist
        var stillExists = await context.Bugs.FindAsync(bug.Id);
        Assert.NotNull(stillExists);
        Assert.IsType<RedirectToActionResult>(result);
    }

    [Fact]
    public async Task DeleteConfirmed_BugWithoutLinkedRun_DeletesBug()
    {
        // Arrange
        var context = CreateContext("DeleteWithoutLinkedRun");
        var bug = new Bug
        {
            Title = "Standalone bug",
            Status = BugStatus.New,
            Priority = BugPriority.Medium,
            Severity = BugSeverity.Minor,
            CreatedDate = DateTime.UtcNow
        };
        context.Bugs.Add(bug);
        await context.SaveChangesAsync();

        var (controller, _) = CreateController(context);

        // Act
        var result = await controller.DeleteConfirmed(bug.Id);

        // Assert: bug should be gone
        var gone = await context.Bugs.FindAsync(bug.Id);
        Assert.Null(gone);
        Assert.IsType<RedirectToActionResult>(result);
    }

    [Fact]
    public async Task Index_Pagination_ReturnsCorrectPageSize()
    {
        // Arrange
        var context = CreateContext("IndexPaginationSize");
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

        var (controller, _) = CreateController(context);

        // Act
        var result = await controller.Index(page: 1, pageSize: 10);
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<BugListViewModel>(viewResult.Model);

        // Assert
        Assert.Equal(10, model.Bugs.Count);
        Assert.Equal(25, model.TotalCount);
        Assert.Equal(3, model.TotalPages);
        Assert.Equal(1, model.CurrentPage);
    }

    [Fact]
    public async Task Index_Pagination_SecondPageReturnsRemainingItems()
    {
        // Arrange
        var context = CreateContext("IndexPaginationPage2");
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

        var (controller, _) = CreateController(context);

        // Act
        var result = await controller.Index(page: 3, pageSize: 10);
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<BugListViewModel>(viewResult.Model);

        // Assert
        Assert.Equal(5, model.Bugs.Count);
        Assert.Equal(3, model.CurrentPage);
    }

    [Fact]
    public async Task Index_SortAscending_OrdersByTitleAscending()
    {
        // Arrange
        var context = CreateContext("IndexSortAsc");
        context.Bugs.AddRange(new[]
        {
            new Bug { Title = "Zebra bug", Status = BugStatus.New, Priority = BugPriority.Medium, Severity = BugSeverity.Minor, CreatedDate = DateTime.UtcNow },
            new Bug { Title = "Alpha bug", Status = BugStatus.New, Priority = BugPriority.Medium, Severity = BugSeverity.Minor, CreatedDate = DateTime.UtcNow },
            new Bug { Title = "Mango bug", Status = BugStatus.New, Priority = BugPriority.Medium, Severity = BugSeverity.Minor, CreatedDate = DateTime.UtcNow }
        });
        await context.SaveChangesAsync();

        var (controller, _) = CreateController(context);

        // Act
        var result = await controller.Index(sortBy: "Title", sortDir: "asc");
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<BugListViewModel>(viewResult.Model);

        // Assert
        var titles = model.Bugs.Select(b => b.Title).ToList();
        Assert.Equal(new[] { "Alpha bug", "Mango bug", "Zebra bug" }, titles);
    }

    [Fact]
    public async Task Index_SortDescending_OrdersByTitleDescending()
    {
        // Arrange
        var context = CreateContext("IndexSortDesc");
        context.Bugs.AddRange(new[]
        {
            new Bug { Title = "Alpha bug", Status = BugStatus.New, Priority = BugPriority.Medium, Severity = BugSeverity.Minor, CreatedDate = DateTime.UtcNow },
            new Bug { Title = "Mango bug", Status = BugStatus.New, Priority = BugPriority.Medium, Severity = BugSeverity.Minor, CreatedDate = DateTime.UtcNow },
            new Bug { Title = "Zebra bug", Status = BugStatus.New, Priority = BugPriority.Medium, Severity = BugSeverity.Minor, CreatedDate = DateTime.UtcNow }
        });
        await context.SaveChangesAsync();

        var (controller, _) = CreateController(context);

        // Act
        var result = await controller.Index(sortBy: "Title", sortDir: "desc");
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<BugListViewModel>(viewResult.Model);

        // Assert
        var titles = model.Bugs.Select(b => b.Title).ToList();
        Assert.Equal(new[] { "Zebra bug", "Mango bug", "Alpha bug" }, titles);
    }

    [Fact]
    public async Task AddComment_ValidComment_AddsCommentAndRedirects()
    {
        // Arrange
        var context = CreateContext("AddCommentValid");
        var bug = new Bug
        {
            Title = "Comment test bug",
            Status = BugStatus.New,
            Priority = BugPriority.Medium,
            Severity = BugSeverity.Minor,
            CreatedDate = DateTime.UtcNow
        };
        context.Bugs.Add(bug);
        await context.SaveChangesAsync();

        var (controller, _) = CreateController(context);

        // Act
        var result = await controller.AddComment(bug.Id, "Investigating root cause.", "QA Tester");

        // Assert
        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(BugsController.Details), redirect.ActionName);

        var comments = context.BugComments.Where(bc => bc.BugId == bug.Id).ToList();
        Assert.Single(comments);
        Assert.Equal("Investigating root cause.", comments[0].Comment);
        Assert.Equal("QA Tester", comments[0].CreatedBy);
    }

    [Fact]
    public async Task AddComment_EmptyComment_ReturnsError()
    {
        // Arrange
        var context = CreateContext("AddCommentEmpty");
        var bug = new Bug
        {
            Title = "Comment test bug",
            Status = BugStatus.New,
            Priority = BugPriority.Medium,
            Severity = BugSeverity.Minor,
            CreatedDate = DateTime.UtcNow
        };
        context.Bugs.Add(bug);
        await context.SaveChangesAsync();

        var (controller, _) = CreateController(context);

        // Act
        var result = await controller.AddComment(bug.Id, "   ", "QA Tester");

        // Assert
        var redirect = Assert.IsType<RedirectToActionResult>(result);
        var tempData = controller.TempData["Error"];
        Assert.Equal("Comment cannot be empty.", tempData);
    }

    [Fact]
    public async Task AddComment_BugNotFound_ReturnsNotFound()
    {
        // Arrange
        var context = CreateContext("AddCommentNotFound");
        await context.SaveChangesAsync();

        var (controller, _) = CreateController(context);

        // Act
        var result = await controller.AddComment(999, "Test comment", "QA Tester");

        // Assert
        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task UpdateStatus_ValidTransition_SendsNotification()
    {
        // Arrange
        var context = CreateContext("NotifyStatusChange");
        var bug = new Bug
        {
            Title = "Notify test bug",
            Status = BugStatus.New,
            Priority = BugPriority.High,
            Severity = BugSeverity.Major,
            CreatedDate = DateTime.UtcNow
        };
        context.Bugs.Add(bug);
        await context.SaveChangesAsync();

        var (controller, notificationMock) = CreateController(context);

        // Act
        await controller.UpdateStatus(bug.Id, BugStatus.InProgress);

        // Assert
        notificationMock.Verify(
            n => n.NotifyAsync(
                It.Is<string>(s => s.Contains("status changed")),
                It.Is<string>(s => s.Contains("to InProgress")),
                It.Is<IDictionary<string, string>>(d => d["NewStatus"] == "InProgress"),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task UpdateStatus_InvalidTransition_DoesNotSendNotification()
    {
        // Arrange
        var context = CreateContext("NotifyNoChange");
        var bug = new Bug
        {
            Title = "No notify test bug",
            Status = BugStatus.New,
            Priority = BugPriority.High,
            Severity = BugSeverity.Major,
            CreatedDate = DateTime.UtcNow
        };
        context.Bugs.Add(bug);
        await context.SaveChangesAsync();

        var (controller, notificationMock) = CreateController(context);

        // Act: New -> Fixed is illegal
        await controller.UpdateStatus(bug.Id, BugStatus.Fixed);

        // Assert
        notificationMock.Verify(
            n => n.NotifyAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<IDictionary<string, string>>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Kanban_ReturnsBugsGroupedByStatus()
    {
        // Arrange
        var context = CreateContext("KanbanGrouped");
        context.Bugs.AddRange(new[]
        {
            new Bug { Title = "New bug 1", Status = BugStatus.New, Priority = BugPriority.Medium, Severity = BugSeverity.Minor, CreatedDate = DateTime.UtcNow },
            new Bug { Title = "New bug 2", Status = BugStatus.New, Priority = BugPriority.High, Severity = BugSeverity.Major, CreatedDate = DateTime.UtcNow },
            new Bug { Title = "In progress bug", Status = BugStatus.InProgress, Priority = BugPriority.Medium, Severity = BugSeverity.Minor, CreatedDate = DateTime.UtcNow },
            new Bug { Title = "Closed bug", Status = BugStatus.Closed, Priority = BugPriority.Low, Severity = BugSeverity.Trivial, CreatedDate = DateTime.UtcNow }
        });
        await context.SaveChangesAsync();

        var (controller, _) = CreateController(context);

        // Act
        var result = await controller.Kanban();
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsAssignableFrom<Dictionary<BugStatus, List<Bug>>>(viewResult.Model);

        // Assert
        Assert.Equal(2, model[BugStatus.New].Count);
        Assert.Equal(1, model[BugStatus.InProgress].Count);
        Assert.Equal(1, model[BugStatus.Closed].Count);
        Assert.Equal(0, model[BugStatus.Fixed].Count);
        Assert.Equal(0, model[BugStatus.Retest].Count);
        Assert.Equal(0, model[BugStatus.Reopened].Count);
    }

    [Fact]
    public async Task KanbanUpdateStatus_ValidTransition_ReturnsJsonSuccess()
    {
        // Arrange
        var context = CreateContext("KanbanUpdateValid");
        var bug = new Bug
        {
            Title = "Kanban update bug",
            Status = BugStatus.New,
            Priority = BugPriority.Medium,
            Severity = BugSeverity.Minor,
            CreatedDate = DateTime.UtcNow
        };
        context.Bugs.Add(bug);
        await context.SaveChangesAsync();

        var (controller, notificationMock) = CreateController(context);

        // Act
        var result = await controller.KanbanUpdateStatus(bug.Id, BugStatus.InProgress);
        var jsonResult = Assert.IsType<JsonResult>(result);
        var json = JsonSerializer.Serialize(jsonResult.Value);
        var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        // Assert
        Assert.True(root.GetProperty("success").GetBoolean());
        Assert.Equal((int)BugStatus.New, root.GetProperty("oldStatus").GetInt32());
        Assert.Equal((int)BugStatus.InProgress, root.GetProperty("newStatus").GetInt32());

        // Verify bug was updated in DB
        var updated = await context.Bugs.FindAsync(bug.Id);
        Assert.Equal(BugStatus.InProgress, updated.Status);

        notificationMock.Verify(
            n => n.NotifyAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<IDictionary<string, string>>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task KanbanUpdateStatus_InvalidTransition_ReturnsJsonError()
    {
        // Arrange
        var context = CreateContext("KanbanUpdateInvalid");
        var bug = new Bug
        {
            Title = "Invalid kanban update",
            Status = BugStatus.New,
            Priority = BugPriority.Medium,
            Severity = BugSeverity.Minor,
            CreatedDate = DateTime.UtcNow
        };
        context.Bugs.Add(bug);
        await context.SaveChangesAsync();

        var (controller, notificationMock) = CreateController(context);

        // Act: New -> Fixed is illegal
        var result = await controller.KanbanUpdateStatus(bug.Id, BugStatus.Fixed);
        var jsonResult = Assert.IsType<JsonResult>(result);
        var json = JsonSerializer.Serialize(jsonResult.Value);
        var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        // Assert
        Assert.False(root.GetProperty("success").GetBoolean());
        Assert.Contains("Cannot change status", root.GetProperty("error").GetString()!);

        // Verify bug was NOT updated
        var unchanged = await context.Bugs.FindAsync(bug.Id);
        Assert.Equal(BugStatus.New, unchanged.Status);

        notificationMock.Verify(
            n => n.NotifyAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<IDictionary<string, string>>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task KanbanUpdateStatus_NonExistentBug_ReturnsJsonError()
    {
        // Arrange
        var context = CreateContext("KanbanUpdateNotFound");
        await context.SaveChangesAsync();

        var (controller, notificationMock) = CreateController(context);

        // Act
        var result = await controller.KanbanUpdateStatus(999, BugStatus.InProgress);
        var jsonResult = Assert.IsType<JsonResult>(result);
        var json = JsonSerializer.Serialize(jsonResult.Value);
        var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        // Assert
        Assert.False(root.GetProperty("success").GetBoolean());
        Assert.Contains("Bug not found", root.GetProperty("error").GetString()!);

        notificationMock.Verify(
            n => n.NotifyAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<IDictionary<string, string>>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }
}
