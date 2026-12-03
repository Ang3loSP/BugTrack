using Microsoft.AspNetCore.Mvc;
using BugTrack.Models;
using BugTrack.Models.Enums;
using BugTrack.Repositories;
using BugTrack.ViewModels;

namespace BugTrack.Controllers
{
    public class TestCasesController : Controller
    {
        private readonly ITestCaseRepository _testCaseRepository;
        private readonly ITestRunRepository _testRunRepository;

        public TestCasesController(ITestCaseRepository testCaseRepository, ITestRunRepository testRunRepository)
        {
            _testCaseRepository = testCaseRepository;
            _testRunRepository = testRunRepository;
        }

        public async Task<IActionResult> Index(
            string? filterModule = null,
            TestPriority? filterPriority = null,
            string? searchTerm = null,
            int page = 1,
            int pageSize = 20,
            string sortBy = "CreatedDate",
            string sortDir = "desc")
        {
            if (page < 1) page = 1;
            pageSize = Math.Clamp(pageSize, 1, 100);

            var testCases = await _testCaseRepository.GetAllAsync(
                filterModule, filterPriority, searchTerm, sortBy, sortDir, page, pageSize);

            var totalCount = await _testCaseRepository.CountAsync(filterModule, filterPriority, searchTerm);

            var modules = await _testCaseRepository.GetDistinctModulesAsync();

            var model = new TestCaseListViewModel
            {
                TestCases = testCases,
                FilterModule = filterModule,
                FilterPriority = filterPriority,
                SearchTerm = searchTerm,
                CurrentPage = page,
                PageSize = pageSize,
                TotalPages = (int)Math.Ceiling(totalCount / (double)pageSize),
                TotalCount = totalCount,
                SortBy = sortBy,
                SortDir = sortDir,
                Modules = modules,
                Priorities = Enum.GetValues(typeof(TestPriority)).Cast<TestPriority>().ToList()
            };

            return View(model);
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var testCase = await _testCaseRepository.GetByIdAsync(id.Value);

            if (testCase == null)
                return NotFound();

            return View(testCase);
        }

        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Title,Module,Preconditions,Steps,ExpectedResult,Priority")] TestCase testCase)
        {
            if (ModelState.IsValid)
            {
                testCase.CreatedDate = DateTime.UtcNow;

                await _testCaseRepository.AddAsync(testCase);
                await _testCaseRepository.SaveChangesAsync();

                TempData["Success"] = "Test case created successfully!";
                return RedirectToAction(nameof(Details), new { id = testCase.Id });
            }
            return View(testCase);
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var testCase = await _testCaseRepository.GetByIdAsync(id.Value);
            if (testCase == null)
                return NotFound();

            return View(testCase);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Title,Module,Preconditions,Steps,ExpectedResult,Priority")] TestCase testCase)
        {
            if (id != testCase.Id)
                return NotFound();

            if (ModelState.IsValid)
            {
                var existing = await _testCaseRepository.GetByIdAsync(id);
                if (existing == null)
                    return NotFound();

                testCase.CreatedDate = existing.CreatedDate;
                testCase.UpdatedDate = DateTime.UtcNow;

                await _testCaseRepository.UpdateAsync(testCase);
                await _testCaseRepository.SaveChangesAsync();

                TempData["Success"] = "Test case updated successfully!";
                return RedirectToAction(nameof(Details), new { id = testCase.Id });
            }
            return View(testCase);
        }

        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            var testCase = await _testCaseRepository.GetByIdAsync(id.Value);

            if (testCase == null)
                return NotFound();

            var testRunCount = await _testCaseRepository.TestRunCountAsync(id.Value);

            ViewBag.TestRunCount = testRunCount;

            return View(testCase);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var testCase = await _testCaseRepository.GetByIdAsync(id);
            if (testCase != null)
            {
                var runCount = await _testCaseRepository.TestRunCountAsync(id);
                if (runCount > 0)
                {
                    TempData["Error"] = "This test case has execution history and cannot be deleted.";
                    return RedirectToAction(nameof(Index));
                }

                try
                {
                    await _testCaseRepository.DeleteAsync(testCase);
                    await _testCaseRepository.SaveChangesAsync();

                    TempData["Success"] = "Test case deleted successfully!";
                }
                catch
                {
                    TempData["Error"] = "This test case is referenced by other records and could not be deleted.";
                    return RedirectToAction(nameof(Index));
                }
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
