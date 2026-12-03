using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using BugTrack.Data;
using BugTrack.Models;
using BugTrack.Models.Enums;
using BugTrack.Repositories;
using BugTrack.Services;
using BugTrack.ViewModels;

namespace BugTrack.Controllers
{
    public class TestRunsController : Controller
    {
        private readonly ITestRunRepository _testRunRepository;
        private readonly ITestCaseRepository _testCaseRepository;
        private readonly IBugRepository _bugRepository;
        private readonly INotificationService _notificationService;
        private readonly ApplicationDbContext _context;

        public TestRunsController(
            ITestRunRepository testRunRepository,
            ITestCaseRepository testCaseRepository,
            IBugRepository bugRepository,
            INotificationService notificationService,
            ApplicationDbContext context)
        {
            _testRunRepository = testRunRepository;
            _testCaseRepository = testCaseRepository;
            _bugRepository = bugRepository;
            _notificationService = notificationService;
            _context = context;
        }

        public async Task<IActionResult> Create(int testCaseId)
        {
            var testCase = await _testCaseRepository.GetByIdAsync(testCaseId);
            if (testCase == null)
                return NotFound();

            var model = new CreateTestRunViewModel
            {
                TestCaseId = testCaseId,
                TestCaseTitle = testCase.Title
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateTestRunViewModel model)
        {
            if (ModelState.IsValid)
            {
                await using var transaction = await _context.Database.BeginTransactionAsync();

                try
                {
                    var testRun = new TestRun
                    {
                        TestCaseId = model.TestCaseId,
                        ExecutedDate = DateTime.UtcNow,
                        ExecutedBy = model.ExecutedBy,
                        ActualResult = model.ActualResult,
                        Result = model.Result,
                        Notes = model.Notes
                    };

                    if (model.Result == TestResult.Fail && model.CreateBugFromFailure)
                    {
                        var bug = new Bug
                        {
                            Title = model.BugTitle ?? $"Bug from failed test: {model.TestCaseTitle}",
                            Description = model.BugDescription ?? "Bug found during test execution.",
                            StepsToReproduce = model.StepsToReproduce ?? "",
                            Severity = model.BugSeverity,
                            Priority = model.BugPriority,
                            Status = BugStatus.New,
                            CreatedDate = DateTime.UtcNow,
                            LinkedTestRunId = null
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

                    if (model.Result == TestResult.Fail)
                    {
                        await _notificationService.NotifyAsync(
                            $"Test run failed — {model.TestCaseTitle}",
                            $"Test case '{model.TestCaseTitle}' failed execution.",
                            new Dictionary<string, string>
                            {
                                ["TestRunId"] = testRun.Id.ToString(),
                                ["TestCaseId"] = model.TestCaseId.ToString(),
                                ["Result"] = model.Result.ToString(),
                                ["ExecutedBy"] = model.ExecutedBy ?? "Unknown"
                            });
                    }
                }
                catch
                {
                    await transaction.RollbackAsync();
                    throw;
                }

                TempData["Success"] = "Test execution recorded successfully!";
                return RedirectToAction("Details", "TestCases", new { id = model.TestCaseId });
            }

            var testCaseForReload = await _testCaseRepository.GetByIdAsync(model.TestCaseId);
            if (testCaseForReload != null)
                model.TestCaseTitle = testCaseForReload.Title;

            return View(model);
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var testRun = await _testRunRepository.GetByIdAsync(id.Value);

            if (testRun == null)
                return NotFound();

            return View(testRun);
        }
    }
}
