using CoursePortal.Helpers;
using CoursePortal.Models;
using CoursePortal.Models.Interfaces;
using CoursePortal.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace CoursePortal.Controllers;

[Authorize(Roles = RoleHomeRedirect.Admin)]
public class AdminController : Controller
{
    private readonly UserManager<IdentityUser> _userManager;
    private readonly ICourseRepository _courses;
    private readonly IStudentRepository _students;
    private readonly IEnrollmentRepository _enrollments;
    private readonly ICourseMessageRepository _messages;
    private readonly ICourseAnnouncementRepository _announcements;

    public AdminController(
        UserManager<IdentityUser> userManager,
        ICourseRepository courses,
        IStudentRepository students,
        IEnrollmentRepository enrollments,
        ICourseMessageRepository messages,
        ICourseAnnouncementRepository announcements)
    {
        _userManager = userManager;
        _courses = courses;
        _students = students;
        _enrollments = enrollments;
        _messages = messages;
        _announcements = announcements;
    }

    public async Task<IActionResult> Home()
    {
        var users = _userManager.Users.ToList();
        var courses = (await _courses.GetAllCourses()).ToList();
        var enrollments = (await _enrollments.GetAllEnrollments()).ToList();
        var students = (await _students.GetAllStudents()).ToList();
        var admins = await _userManager.GetUsersInRoleAsync(RoleHomeRedirect.Admin);
        var mentors = await _userManager.GetUsersInRoleAsync(RoleHomeRedirect.Mentor);

        return View(new AdminDashboardViewModel
        {
            UserCount = users.Count,
            MentorCount = mentors.Count,
            StudentCount = students.Count,
            AdminCount = admins.Count,
            CourseCount = courses.Count,
            EnrollmentCount = enrollments.Count,
            PendingCount = enrollments.Count(e => e.Status == EnrollmentStatuses.Pending),
            MessageCount = await _messages.CountAll(),
            AnnouncementCount = await _announcements.CountAll(),
            Courses = courses.Take(8),
            RecentEnrollments = enrollments.Take(8),
            RecentMessages = await _messages.GetRecent(8),
            RecentAnnouncements = (await _announcements.GetAll()).Take(8)
        });
    }

    public async Task<IActionResult> Users()
    {
        var rows = new List<AdminUserRow>();
        foreach (var user in _userManager.Users.OrderBy(u => u.Email))
        {
            rows.Add(new AdminUserRow
            {
                UserId = user.Id,
                Email = user.Email ?? user.UserName ?? user.Id,
                Roles = await _userManager.GetRolesAsync(user),
                IsDefaultAdmin = string.Equals(user.Email, AdminSeed.DefaultEmail, StringComparison.OrdinalIgnoreCase)
            });
        }

        return View(new AdminUsersViewModel { Users = rows });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> GrantAdmin(string userId)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user == null)
        {
            TempData["Error"] = "User not found.";
            return RedirectToAction(nameof(Users));
        }

        if (!await _userManager.IsInRoleAsync(user, RoleHomeRedirect.Admin))
            await _userManager.AddToRoleAsync(user, RoleHomeRedirect.Admin);

        TempData["Success"] = $"{user.Email} is now an admin.";
        return RedirectToAction(nameof(Users));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RevokeAdmin(string userId)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user == null)
        {
            TempData["Error"] = "User not found.";
            return RedirectToAction(nameof(Users));
        }

        if (string.Equals(user.Email, AdminSeed.DefaultEmail, StringComparison.OrdinalIgnoreCase))
        {
            TempData["Error"] = "The default admin cannot be removed.";
            return RedirectToAction(nameof(Users));
        }

        var admins = await _userManager.GetUsersInRoleAsync(RoleHomeRedirect.Admin);
        if (admins.Count <= 1)
        {
            TempData["Error"] = "The platform must keep at least one admin.";
            return RedirectToAction(nameof(Users));
        }

        if (await _userManager.IsInRoleAsync(user, RoleHomeRedirect.Admin))
            await _userManager.RemoveFromRoleAsync(user, RoleHomeRedirect.Admin);

        TempData["Success"] = $"Admin access removed from {user.Email}.";
        return RedirectToAction(nameof(Users));
    }

    public async Task<IActionResult> Mentors()
    {
        var mentors = await _userManager.GetUsersInRoleAsync(RoleHomeRedirect.Mentor);
        var courses = (await _courses.GetAllCourses()).ToList();
        var enrollments = (await _enrollments.GetAllEnrollments()).ToList();

        var rows = mentors
            .OrderBy(m => m.Email)
            .Select(mentor =>
            {
                var mentorCourses = courses.Where(c => c.MentorUserId == mentor.Id).ToList();
                var courseIds = mentorCourses.Select(c => c.CourseId).ToHashSet();
                var mentorEnrollments = enrollments.Where(e => courseIds.Contains(e.CourseId)).ToList();
                return new AdminMentorRow
                {
                    UserId = mentor.Id,
                    Email = mentor.Email ?? mentor.UserName ?? mentor.Id,
                    CourseCount = mentorCourses.Count,
                    StudentCount = mentorEnrollments.Count(e => e.Status == EnrollmentStatuses.Enrolled),
                    PendingCount = mentorEnrollments.Count(e => e.Status == EnrollmentStatuses.Pending)
                };
            });

        return View(rows);
    }

    public async Task<IActionResult> Mentor(string id)
    {
        var mentor = await _userManager.FindByIdAsync(id);
        if (mentor == null || !await _userManager.IsInRoleAsync(mentor, RoleHomeRedirect.Mentor))
            return NotFound();

        var courses = (await _courses.GetCoursesByMentorUserId(mentor.Id)).ToList();
        var courseIds = courses.Select(c => c.CourseId).ToHashSet();
        var enrollments = (await _enrollments.GetAllEnrollments()).Where(e => courseIds.Contains(e.CourseId));

        return View(new AdminMentorDetailsViewModel
        {
            UserId = mentor.Id,
            Email = mentor.Email ?? mentor.UserName ?? mentor.Id,
            Courses = courses,
            Enrollments = enrollments
        });
    }

    public async Task<IActionResult> Students()
    {
        return View(await _students.GetAllStudents());
    }

    public async Task<IActionResult> Student(int id)
    {
        var student = await _students.GetStudentById(id);
        if (student == null) return NotFound();

        return View(new AdminStudentDetailsViewModel
        {
            Student = student,
            Enrollments = await _enrollments.GetByStudentId(id)
        });
    }

    public async Task<IActionResult> Courses()
    {
        return View(await _courses.GetAllCourses());
    }

    public async Task<IActionResult> Course(int id)
    {
        var course = await _courses.GetCourseById(id);
        if (course == null) return NotFound();

        var mentor = string.IsNullOrEmpty(course.MentorUserId)
            ? null
            : await _userManager.FindByIdAsync(course.MentorUserId);
        var enrollments = (await _enrollments.GetByCourseId(id)).ToList();
        var enrolledIds = enrollments
            .Where(e => e.Status == EnrollmentStatuses.Enrolled)
            .Select(e => e.StudentId)
            .ToHashSet();

        return View(new AdminCourseDetailsViewModel
        {
            Course = course,
            MentorEmail = mentor?.Email ?? "Unassigned",
            PendingRequests = enrollments.Where(e => e.Status == EnrollmentStatuses.Pending),
            Enrollments = enrollments,
            StudentsToAdd = (await _students.GetAllStudents()).Where(s => !enrolledIds.Contains(s.StudentId)),
            Messages = await _messages.GetByCourseId(id),
            Announcements = await _announcements.GetByCourseId(id)
        });
    }

    [HttpGet]
    public async Task<IActionResult> CreateCourse()
    {
        return View(new AdminCreateCourseViewModel
        {
            Course = new Course { IsActive = true },
            Mentors = await _userManager.GetUsersInRoleAsync(RoleHomeRedirect.Mentor)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateCourse(Course course)
    {
        if (string.IsNullOrWhiteSpace(course.MentorUserId))
            ModelState.AddModelError(nameof(course.MentorUserId), "Choose a mentor for this course.");

        if (!ModelState.IsValid)
        {
            return View(new AdminCreateCourseViewModel
            {
                Course = course,
                Mentors = await _userManager.GetUsersInRoleAsync(RoleHomeRedirect.Mentor)
            });
        }

        course.CreatedDate = DateTime.Now;
        await _courses.AddCourse(course);
        TempData["Success"] = "Course created.";
        return RedirectToAction(nameof(Courses));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleCourse(int id)
    {
        var course = await _courses.GetCourseById(id);
        if (course == null) return NotFound();

        course.IsActive = !course.IsActive;
        await _courses.UpdateCourse(course);
        TempData["Success"] = course.IsActive ? "Course activated." : "Course deactivated.";
        return RedirectToAction(nameof(Course), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int enrollmentId)
    {
        return await SetEnrollmentStatusAsync(enrollmentId, EnrollmentStatuses.Enrolled, "Request approved.");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int enrollmentId)
    {
        return await SetEnrollmentStatusAsync(enrollmentId, EnrollmentStatuses.Rejected, "Request rejected.");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddStudent(int courseId, int studentId)
    {
        var course = await _courses.GetCourseById(courseId);
        if (course == null) return NotFound();

        var student = await _students.GetStudentById(studentId);
        if (student == null)
        {
            TempData["Error"] = "Student not found.";
            return RedirectToAction(nameof(Course), new { id = courseId });
        }

        var existing = await _enrollments.GetByStudentAndCourse(studentId, courseId);
        if (existing != null)
        {
            if (existing.Status == EnrollmentStatuses.Enrolled)
            {
                TempData["Error"] = "Student is already enrolled.";
                return RedirectToAction(nameof(Course), new { id = courseId });
            }

            existing.Status = EnrollmentStatuses.Enrolled;
            existing.EnrollmentDate = DateTime.UtcNow;
            await _enrollments.UpdateEnrollment(existing);
        }
        else
        {
            await _enrollments.AddEnrollment(new Enrollment
            {
                StudentId = studentId,
                CourseId = courseId,
                EnrollmentDate = DateTime.UtcNow,
                Status = EnrollmentStatuses.Enrolled,
                Grade = string.Empty
            });
        }

        TempData["Success"] = "Student added to the course.";
        return RedirectToAction(nameof(Course), new { id = courseId });
    }

    public async Task<IActionResult> Chats()
    {
        return View(await _courses.GetAllCourses());
    }

    public async Task<IActionResult> Marks()
    {
        return View(await _courses.GetAllCourses());
    }

    public async Task<IActionResult> Announcements()
    {
        ViewBag.Courses = (await _courses.GetAllCourses()).ToDictionary(c => c.CourseId, c => c.CourseName);
        return View(await _announcements.GetAll());
    }

    private async Task<IActionResult> SetEnrollmentStatusAsync(int enrollmentId, string status, string success)
    {
        var enrollment = await _enrollments.GetEnrollmentById(enrollmentId);
        if (enrollment == null)
        {
            TempData["Error"] = "Enrollment not found.";
            return RedirectToAction(nameof(Home));
        }

        if (enrollment.Status != EnrollmentStatuses.Pending)
        {
            TempData["Error"] = "Only pending requests can be updated.";
            return RedirectToAction(nameof(Course), new { id = enrollment.CourseId });
        }

        enrollment.Status = status;
        await _enrollments.UpdateEnrollment(enrollment);
        TempData["Success"] = success;
        return RedirectToAction(nameof(Course), new { id = enrollment.CourseId });
    }
}
