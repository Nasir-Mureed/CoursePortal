using CoursePortal.Helpers;
using CoursePortal.Models;
using CoursePortal.Models.Interfaces;
using CoursePortal.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace CoursePortal.Controllers;

[Authorize(Roles = RoleHomeRedirect.Mentor)]
public class MentorController : Controller
{
    private readonly ICourseRepository _courses;
    private readonly IStudentRepository _students;
    private readonly IEnrollmentRepository _enrollments;
    private readonly UserManager<IdentityUser> _userManager;

    public MentorController(
        ICourseRepository courses,
        IStudentRepository students,
        IEnrollmentRepository enrollments,
        UserManager<IdentityUser> userManager)
    {
        _courses = courses;
        _students = students;
        _enrollments = enrollments;
        _userManager = userManager;
    }

    // Mentor dashboard: own courses and their enrollments
    public async Task<IActionResult> Home()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();

        var courses = (await _courses.GetCoursesByMentorUserId(user.Id)).ToList();
        var courseIds = courses.Select(c => c.CourseId).ToHashSet();
        var enrollments = (await _enrollments.GetAllEnrollments())
            .Where(e => courseIds.Contains(e.CourseId));
        var studentIds = enrollments.Select(e => e.StudentId).ToHashSet();
        var students = (await _students.GetAllStudents())
            .Where(s => studentIds.Contains(s.StudentId));

        return View(new MentorHomeViewModel
        {
            Courses = courses,
            Students = students,
            Enrollments = enrollments
        });
    }

    [HttpGet]
    public IActionResult CreateCourse()
    {
        return View(new Course { IsActive = true });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateCourse(Course course)
    {
        if (!ModelState.IsValid)
            return View(course);

        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();

        course.CreatedDate = DateTime.Now;
        course.MentorUserId = user.Id;
        await _courses.AddCourse(course);

        TempData["Success"] = "Course created successfully!";
        return RedirectToAction(nameof(Home));
    }

    public async Task<IActionResult> Manage(int id)
    {
        var course = await GetOwnedCourseAsync(id);
        if (course == null) return Forbid();

        var enrollments = (await _enrollments.GetByCourseId(id)).ToList();
        var enrolledIds = enrollments
            .Where(e => e.Status == EnrollmentStatuses.Enrolled)
            .Select(e => e.StudentId)
            .ToHashSet();

        return View(new CourseManageViewModel
        {
            Course = course,
            PendingRequests = enrollments.Where(e => e.Status == EnrollmentStatuses.Pending),
            EnrolledStudents = enrollments.Where(e => e.Status == EnrollmentStatuses.Enrolled),
            StudentsToAdd = (await _students.GetAllStudents()).Where(s => !enrolledIds.Contains(s.StudentId))
        });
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
        var course = await GetOwnedCourseAsync(courseId);
        if (course == null) return Forbid();

        var student = await _students.GetStudentById(studentId);
        if (student == null)
        {
            TempData["Error"] = "Student not found.";
            return RedirectToAction(nameof(Manage), new { id = courseId });
        }

        var existing = await _enrollments.GetByStudentAndCourse(studentId, courseId);
        if (existing != null)
        {
            if (existing.Status == EnrollmentStatuses.Enrolled)
            {
                TempData["Error"] = "Student is already enrolled.";
                return RedirectToAction(nameof(Manage), new { id = courseId });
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
        return RedirectToAction(nameof(Manage), new { id = courseId });
    }

    private async Task<IActionResult> SetEnrollmentStatusAsync(int enrollmentId, string status, string success)
    {
        var enrollment = await _enrollments.GetEnrollmentById(enrollmentId);
        if (enrollment == null)
        {
            TempData["Error"] = "Enrollment not found.";
            return RedirectToAction(nameof(Home));
        }

        var course = await GetOwnedCourseAsync(enrollment.CourseId);
        if (course == null) return Forbid();

        if (enrollment.Status != EnrollmentStatuses.Pending)
        {
            TempData["Error"] = "Only pending requests can be updated.";
            return RedirectToAction(nameof(Manage), new { id = enrollment.CourseId });
        }

        enrollment.Status = status;
        await _enrollments.UpdateEnrollment(enrollment);
        TempData["Success"] = success;
        return RedirectToAction(nameof(Manage), new { id = enrollment.CourseId });
    }

    private async Task<Course?> GetOwnedCourseAsync(int courseId)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return null;

        var course = await _courses.GetCourseById(courseId);
        if (course == null) return null;
        if (!string.Equals(course.MentorUserId, user.Id, StringComparison.Ordinal))
            return null;

        return course;
    }
}
