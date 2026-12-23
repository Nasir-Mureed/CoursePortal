using CoursePortal.Helpers;
using CoursePortal.Models;
using CoursePortal.Models.Interfaces;
using CoursePortal.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace CoursePortal.Controllers;

[Authorize(Roles = RoleHomeRedirect.Student)]
public class StudentController : Controller
{
    private readonly ICourseRepository _courses;
    private readonly IStudentRepository _students;
    private readonly IEnrollmentRepository _enrollments;
    private readonly UserManager<IdentityUser> _userManager;

    public StudentController(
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

    // Student dashboard: available courses + my requests/enrollments
    public async Task<IActionResult> Home()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();

        var student = await _students.GetStudentByUserId(user.Id);
        var enrollments = student == null
            ? Enumerable.Empty<EnrollmentDetails>()
            : await _enrollments.GetByStudentId(student.StudentId);

        var blockedIds = enrollments
            .Where(e => e.Status is EnrollmentStatuses.Pending or EnrollmentStatuses.Enrolled)
            .Select(e => e.CourseId)
            .ToHashSet();
        var available = (await _courses.GetActiveCourses())
            .Where(c => !blockedIds.Contains(c.CourseId));

        return View(new StudentHomeViewModel
        {
            Student = student,
            AvailableCourses = available,
            MyEnrollments = enrollments
        });
    }

    // Request to join a course; owning mentor approves later
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RequestCourse(int courseId)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();

        var student = await _students.GetStudentByUserId(user.Id);
        if (student == null)
        {
            TempData["Error"] = "Student profile not found.";
            return RedirectToAction(nameof(Home));
        }

        var course = await _courses.GetCourseById(courseId);
        if (course == null || !course.IsActive)
        {
            TempData["Error"] = "Course is not available.";
            return RedirectToAction(nameof(Home));
        }

        var existing = await _enrollments.GetByStudentAndCourse(student.StudentId, courseId);
        if (existing != null)
        {
            if (existing.Status is EnrollmentStatuses.Pending or EnrollmentStatuses.Enrolled)
            {
                TempData["Error"] = "You already have a request or enrollment for this course.";
                return RedirectToAction(nameof(Home));
            }

            existing.Status = EnrollmentStatuses.Pending;
            existing.EnrollmentDate = DateTime.UtcNow;
            existing.Grade = string.Empty;
            await _enrollments.UpdateEnrollment(existing);
            TempData["Success"] = "Course request sent again.";
            return RedirectToAction(nameof(Home));
        }

        await _enrollments.AddEnrollment(new Enrollment
        {
            StudentId = student.StudentId,
            CourseId = courseId,
            EnrollmentDate = DateTime.UtcNow,
            Status = EnrollmentStatuses.Pending,
            Grade = string.Empty
        });

        TempData["Success"] = "Course request sent. Wait for the mentor to approve it.";
        return RedirectToAction(nameof(Home));
    }
}
