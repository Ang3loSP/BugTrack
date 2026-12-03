using BugTrack.Models;
using BugTrack.Models.Enums;

namespace BugTrack.ViewModels
{
    public class TestCaseListViewModel
    {
        public List<TestCase> TestCases { get; set; } = new();
        public string? FilterModule { get; set; }
        public TestPriority? FilterPriority { get; set; }
        public string? SearchTerm { get; set; }

        public int CurrentPage { get; set; } = 1;
        public int PageSize { get; set; } = 20;
        public int TotalPages { get; set; } = 1;
        public int TotalCount { get; set; } = 0;
        public string? SortBy { get; set; }
        public string? SortDir { get; set; }

        public List<string> Modules { get; set; } = new();
        public List<TestPriority> Priorities { get; set; } = new();
    }
}