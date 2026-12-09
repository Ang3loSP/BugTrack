using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Collections.Generic;
using System.Linq;
using BugTrack.Models;
using BugTrack.Models.Enums;
using BugTrack.Repositories;
using BugTrack.Services;
using BugTrack.ViewModels;

namespace BugTrack.Controllers
{
    public class BugsController : Controller
    {
        private readonly IBugRepository _bugRepository;
        private readonly IBugCommentRepository _commentRepository;
        private readonly BugStatusService _statusService;
        private readonly INotificationService _notificationService;
        private readonly ILogger<BugsController> _logger;

        public BugsController(
            IBugRepository bugRepository,
            IBugCommentRepository commentRepository,
            BugStatusService statusService,
            INotificationService notificationService,
            ILogger<BugsController> logger)
        {
            _bugRepository = bugRepository;
            _commentRepository = commentRepository;
            _statusService = statusService;
            _notificationService = notificationService;
            _logger = logger;
        }

        public async Task<IActionResult> Index(
            BugStatus? statusFilter = null,
            BugPriority? priorityFilter = null,
            BugSeverity? severityFilter = null,
            string? searchTerm = null,
            int page = 1,
            int pageSize = 20,
            string sortBy = "CreatedDate",
            string sortDir = "desc")
        {
            if (page < 1) page = 1;
            pageSize = Math.Clamp(pageSize, 1, 100);

            var bugs = await _bugRepository.GetAllAsync(
                statusFilter, priorityFilter, severityFilter, searchTerm,
                sortBy, sortDir, page, pageSize);

            var totalCount = await _bugRepository.CountAsync(
                statusFilter, priorityFilter, severityFilter, searchTerm);

            var model = new BugListViewModel
            {
                Bugs = bugs,
                FilterStatus = statusFilter,
                FilterPriority = priorityFilter,
                FilterSeverity = severityFilter,
                SearchTerm = searchTerm,
                CurrentPage = page,
                PageSize = pageSize,
                TotalPages = (int)Math.Ceiling(totalCount / (double)pageSize),
                TotalCount = totalCount,
                SortBy = sortBy,
                SortDir = sortDir,
                Statuses = Enum.GetValues(typeof(BugStatus)).Cast<BugStatus>().ToList(),
                Priorities = Enum.GetValues(typeof(BugPriority)).Cast<BugPriority>().ToList(),
                Severities = Enum.GetValues(typeof(BugSeverity)).Cast<BugSeverity>().ToList()
            };

            return View(model);
        }

        public async Task<IActionResult> Kanban()
        {
            var kanban = await _bugRepository.GetAllGroupedByStatusAsync();

            ViewBag.AvailableTransitions = Enum.GetValues(typeof(BugStatus))
                .Cast<BugStatus>()
                .ToDictionary(
                    s => s,
                    s => _statusService.GetAvailableTransitions(s)
                );

            return View(kanban);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> KanbanUpdateStatus(int id, BugStatus newStatus)
        {
            var bug = await _bugRepository.GetByIdAsync(id);
            if (bug == null)
                return Json(new { success = false, error = "Bug not found." });

            var oldStatus = bug.Status;
            if (!_statusService.CanTransition(oldStatus, newStatus))
            {
                return Json(new { success = false, error = $"Cannot change status from {oldStatus} to {newStatus}." });
            }

            bug.Status = newStatus;
            bug.UpdatedDate = DateTime.UtcNow;
            await _bugRepository.UpdateAsync(bug);
            await _bugRepository.SaveChangesAsync();

            await _notificationService.NotifyAsync(
                $"Bug #{id} status changed (Kanban)",
                $"Status moved from {oldStatus} to {newStatus}",
                new Dictionary<string, string>
                {
                    ["BugId"] = id.ToString(),
                    ["Title"] = bug.Title,
                    ["OldStatus"] = oldStatus.ToString(),
                    ["NewStatus"] = newStatus.ToString()
                });

            return Json(new { success = true, oldStatus, newStatus });
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var bug = await _bugRepository.GetByIdAsync(id.Value);

            if (bug == null)
                return NotFound();

            ViewBag.AvailableTransitions = _statusService.GetAvailableTransitions(bug.Status);

            return View(bug);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(int id, BugStatus newStatus)
        {
            var bug = await _bugRepository.GetByIdAsync(id);
            if (bug == null)
                return NotFound();

            if (!_statusService.CanTransition(bug.Status, newStatus))
            {
                TempData["Error"] = $"Cannot change status from {bug.Status} to {newStatus}";
                return RedirectToAction(nameof(Details), new { id });
            }

            var oldStatus = bug.Status;
            bug.Status = newStatus;
            bug.UpdatedDate = DateTime.UtcNow;
            await _bugRepository.UpdateAsync(bug);
            await _bugRepository.SaveChangesAsync();

            await _notificationService.NotifyAsync(
                $"Bug #{id} status changed",
                $"Status moved from {oldStatus} to {newStatus}",
                new Dictionary<string, string>
                {
                    ["BugId"] = id.ToString(),
                    ["Title"] = bug.Title,
                    ["OldStatus"] = oldStatus.ToString(),
                    ["NewStatus"] = newStatus.ToString()
                });

            TempData["Success"] = $"Bug status updated to {newStatus}";
            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddComment(int id, string commentText, string createdBy)
        {
            if (string.IsNullOrWhiteSpace(commentText))
            {
                TempData["Error"] = "Comment cannot be empty.";
                return RedirectToAction(nameof(Details), new { id });
            }

            var bug = await _bugRepository.GetByIdAsync(id);
            if (bug == null)
                return NotFound();

            var comment = new BugComment
            {
                BugId = id,
                Comment = commentText.Trim(),
                CreatedBy = string.IsNullOrWhiteSpace(createdBy) ? "Unknown" : createdBy.Trim(),
                CreatedAt = DateTime.UtcNow
            };

            await _commentRepository.AddAsync(comment);
            await _commentRepository.SaveChangesAsync();

            TempData["Success"] = "Comment added.";
            return RedirectToAction(nameof(Details), new { id });
        }

        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Title,Description,StepsToReproduce,Severity,Priority,AssignedTo")] Bug bug)
        {
            if (ModelState.IsValid)
            {
                bug.CreatedDate = DateTime.UtcNow;
                bug.Status = BugStatus.New;

                await _bugRepository.AddAsync(bug);
                await _bugRepository.SaveChangesAsync();

                TempData["Success"] = "Bug created successfully!";
                return RedirectToAction(nameof(Details), new { id = bug.Id });
            }
            return View(bug);
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var bug = await _bugRepository.GetByIdAsync(id.Value);
            if (bug == null)
                return NotFound();

            return View(bug);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Title,Description,StepsToReproduce,Severity,Priority,AssignedTo")] Bug bug)
        {
            if (id != bug.Id)
                return NotFound();

            if (ModelState.IsValid)
            {
                var existing = await _bugRepository.GetByIdAsync(id);
                if (existing == null)
                    return NotFound();

                bug.Status = existing.Status;
                bug.CreatedDate = existing.CreatedDate;
                bug.LinkedTestRunId = existing.LinkedTestRunId;
                bug.UpdatedDate = DateTime.UtcNow;

                await _bugRepository.UpdateAsync(bug);
                await _bugRepository.SaveChangesAsync();

                TempData["Success"] = "Bug updated successfully!";
                return RedirectToAction(nameof(Details), new { id = bug.Id });
            }
            return View(bug);
        }

        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            var bug = await _bugRepository.GetByIdAsync(id.Value);

            if (bug == null)
                return NotFound();

            var linkedRunCount = await _bugRepository.HasLinkedTestRunsAsync(id.Value);

            ViewBag.LinkedRunCount = linkedRunCount ? 1 : 0;

            return View(bug);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var bug = await _bugRepository.GetByIdAsync(id);
            if (bug != null)
            {
                var linkedRunCount = await _bugRepository.HasLinkedTestRunsAsync(id);
                if (linkedRunCount)
                {
                    TempData["Error"] = "This bug is linked to test run(s) and cannot be deleted.";
                    return RedirectToAction(nameof(Index));
                }

                try
                {
                    await _bugRepository.DeleteAsync(bug);
                    await _bugRepository.SaveChangesAsync();

                    TempData["Success"] = "Bug deleted successfully!";
                }
                catch (DbUpdateException ex)
                {
                    _logger.LogError(ex, "Failed to delete bug {BugId} due to database constraint", id);
                    TempData["Error"] = "This bug is referenced by other records and could not be deleted.";
                    return RedirectToAction(nameof(Index));
                }
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
