using Microsoft.AspNetCore.Identity;

namespace CoursePortal.Models.ViewModels;

public class AdminUserRow
{
    public string UserId { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public IList<string> Roles { get; set; } = [];
    public bool IsDefaultAdmin { get; set; }
}

public class AdminMentorRow
{
    public string UserId { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public int CourseCount { get; set; }
    public int StudentCount { get; set; }
    public int PendingCount { get; set; }
}

public class AdminDashboardViewModel
{
    public int UserCount { get; set; }
    public int MentorCount { get; set; }
    public int StudentCount { get; set; }
    public int AdminCount { get; set; }
    public int CourseCount { get; set; }
    public int EnrollmentCount { get; set; }
    public int PendingCount { get; set; }
    public int MessageCount { get; set; }
    public int AnnouncementCount { get; set; }
    public IEnumerable<Course> Courses { get; set; } = [];
    public IEnumerable<EnrollmentDetails> RecentEnrollments { get; set; } = [];
    public IEnumerable<CourseMessage> RecentMessages { get; set; } = [];
    public IEnumerable<CourseAnnouncement> RecentAnnouncements { get; set; } = [];
}

public class AdminMentorDetailsViewModel
{
    public string UserId { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public IEnumerable<Course> Courses { get; set; } = [];
    public IEnumerable<EnrollmentDetails> Enrollments { get; set; } = [];
}

public class AdminStudentDetailsViewModel
{
    public Student Student { get; set; } = null!;
    public IEnumerable<EnrollmentDetails> Enrollments { get; set; } = [];
}

public class AdminCourseDetailsViewModel
{
    public Course Course { get; set; } = null!;
    public string MentorEmail { get; set; } = string.Empty;
    public IEnumerable<EnrollmentDetails> PendingRequests { get; set; } = [];
    public IEnumerable<EnrollmentDetails> Enrollments { get; set; } = [];
    public IEnumerable<Student> StudentsToAdd { get; set; } = [];
    public IEnumerable<CourseMessage> Messages { get; set; } = [];
    public IEnumerable<CourseAnnouncement> Announcements { get; set; } = [];
}

public class AdminUsersViewModel
{
    public IEnumerable<AdminUserRow> Users { get; set; } = [];
}

public class AdminCreateCourseViewModel
{
    public Course Course { get; set; } = new() { IsActive = true };
    public IEnumerable<IdentityUser> Mentors { get; set; } = [];
}
