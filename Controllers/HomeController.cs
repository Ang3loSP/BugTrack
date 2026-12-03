using Microsoft.AspNetCore.Mvc;
using BugTrack.Models;
using BugTrack.Models.Enums;
using BugTrack.Repositories;
using BugTrack.ViewModels;

namespace BugTrack.Controllers
{
    public class HomeController : Controller
    {
        private readonly IBugRepository _bugRepository;
        private readonly ITestCaseRepository _testCaseRepository;
        private readonly ITestRunRepository _testRunRepository;

        public HomeController(
            IBugRepository bugRepository,
            ITestCaseRepository testCaseRepository,
            ITestRunRepository testRunRepository)
        {
            _bugRepository = bugRepository;
            _testCaseRepository = testCaseRepository;
            _testRunRepository = testRunRepository;
        }

        public async Task<IActionResult> Index()
        {
            var totalBugs = await _bugRepository.CountAsync();
            var openBugs = await _bugRepository.CountOpenAsync();

            var bugsByPriority = await _bugRepository.GetCountsByPriorityAsync();
            var bugsByStatus = await _bugRepository.GetCountsByStatusAsync();

            var totalTestCases = await _testCaseRepository.CountAsync();
            var testCasesByPriority = await _testCaseRepository.GetCountsByPriorityAsync();

            var totalTestRuns = await _testRunRepository.CountAsync();
            var runsByResult = await _testRunRepository.GetCountsByResultAsync();

            var passCount = runsByResult.GetValueOrDefault(TestResult.Pass);
            var failCount = runsByResult.GetValueOrDefault(TestResult.Fail);
            var executed = passCount + failCount;
            var passRate = executed > 0 ? (double)passCount / executed * 100 : 0;

            var recentTestRuns = await _testRunRepository.GetRecentAsync(10);
            var recentBugs = await _bugRepository.GetRecentAsync(10);

            var dashboard = new DashboardViewModel
            {
                TotalBugs = totalBugs,
                OpenBugs = openBugs,
                BugsByPriorityLow = bugsByPriority.GetValueOrDefault(BugPriority.Low),
                BugsByPriorityMedium = bugsByPriority.GetValueOrDefault(BugPriority.Medium),
                BugsByPriorityHigh = bugsByPriority.GetValueOrDefault(BugPriority.High),
                BugsByPriorityCritical = bugsByPriority.GetValueOrDefault(BugPriority.Critical),
                TotalTestCases = totalTestCases,
                TestCasesByPriorityLow = testCasesByPriority.GetValueOrDefault(TestPriority.Low),
                TestCasesByPriorityMedium = testCasesByPriority.GetValueOrDefault(TestPriority.Medium),
                TestCasesByPriorityHigh = testCasesByPriority.GetValueOrDefault(TestPriority.High),
                TotalTestRuns = totalTestRuns,
                PassRate = passRate,
                RecentTestRuns = recentTestRuns,
                RecentBugs = recentBugs
            };

            foreach (BugStatus status in Enum.GetValues(typeof(BugStatus)))
            {
                dashboard.BugsByStatus[status] = bugsByStatus.GetValueOrDefault(status);
            }

            foreach (TestResult result in Enum.GetValues(typeof(TestResult)))
            {
                dashboard.TestRunsByResult[result] = runsByResult.GetValueOrDefault(result);
            }

            return View(dashboard);
        }

        public IActionResult Error()
        {
            return View();
        }
    }
}
