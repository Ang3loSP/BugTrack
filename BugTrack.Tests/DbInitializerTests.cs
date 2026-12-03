using BugTrack.Data;
using BugTrack.Models;
using BugTrack.Models.Enums;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace BugTrack.Tests;

public class DbInitializerTests
{
    [Fact]
    public void Seed_FreshDatabase_SeedsDataWithoutThrowing()
    {
        // Arrange
        var options = new Microsoft.EntityFrameworkCore.DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase("InitializerFreshDb")
            .Options;
        using var context = new ApplicationDbContext(options);

        // Act: should not throw
        DbInitializer.Seed(context);

        // Assert: seed data is present
        Assert.Equal(2, context.TestCases.Count());
        Assert.Equal(2, context.Bugs.Count());
        Assert.Equal(2, context.TestRuns.Count());

        // Verify seeded entities have expected values
        var loginBug = context.Bugs.FirstOrDefault(b => b.Title.Contains("Login button"));
        Assert.NotNull(loginBug);
        Assert.Equal(BugStatus.New, loginBug.Status);
        Assert.Equal(BugPriority.High, loginBug.Priority);
        Assert.Equal(BugSeverity.Major, loginBug.Severity);

        var passwordBug = context.Bugs.FirstOrDefault(b => b.Title.Contains("Password reset"));
        Assert.NotNull(passwordBug);
        Assert.Equal(BugStatus.InProgress, passwordBug.Status);

        var authTestCase = context.TestCases.FirstOrDefault(tc => tc.Module == "Authentication");
        Assert.NotNull(authTestCase);
        Assert.Equal(TestPriority.High, authTestCase.Priority);

        // Verify test run links bug
        var failedRun = context.TestRuns.FirstOrDefault(tr => tr.Result == TestResult.Fail);
        Assert.NotNull(failedRun);
        Assert.NotNull(failedRun.LinkedBugId);
    }

    [Fact]
    public void Seed_AlreadySeededDatabase_DoesNotDuplicate()
    {
        // Arrange
        var options = new Microsoft.EntityFrameworkCore.DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase("InitializerAlreadySeeded")
            .Options;
        using var context = new ApplicationDbContext(options);

        // Act: seed twice
        DbInitializer.Seed(context);
        DbInitializer.Seed(context);

        // Assert: no duplication
        Assert.Equal(2, context.TestCases.Count());
        Assert.Equal(2, context.Bugs.Count());
        Assert.Equal(2, context.TestRuns.Count());
    }
}
