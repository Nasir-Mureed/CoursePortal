using CoursePortal.Helpers;
using CoursePortal.Hubs;
using CoursePortal.Models;
using CoursePortal.Models.Interfaces;
using CoursePortal.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;

namespace CoursePortal.Controllers;

[Authorize(Roles = RoleHomeRedirect.Student + "," + RoleHomeRedirect.Mentor + "," + RoleHomeRedirect.Admin)]
public class CourseController : Controller
{
    private readonly ICourseRepository _courses;
    private readonly IStudentRepository _students;
    private readonly IEnrollmentRepository _enrollments;
    private readonly ICourseMessageRepository _messages;
    private readonly ICourseAnnouncementRepository _announcements;
    private readonly UserManager<IdentityUser> _userManager;
    private readonly IHubContext<CourseHub> _hub;

    public CourseController(
        ICourseRepository courses,
        IStudentRepository students,
        IEnrollmentRepository enrollments,
        ICourseMessageRepository messages,
        ICourseAnnouncementRepository announcements,
        UserManager<IdentityUser> userManager,
        IHubContext<CourseHub> hub)
    {
        _courses = courses;
        _students = students;
        _enrollments = enrollments;
        _messages = messages;
        _announcements = announcements;
        _userManager = userManager;
        _hub = hub;
    }

    public async Task<IActionResult> Chat(int id)
    {
        var member = await GetWorkspaceMemberAsync(id);
        if (member == null) return Forbid();

        return View(new CourseChatViewModel
        {
            Course = member.Course,
            IsMentor = member.IsMentor,
            IsAdmin = member.IsAdmin,
            DisplayName = member.DisplayName,
            CurrentUserId = member.UserId,
            Messages = await _messages.GetByCourseId(id)
        });
    }

    public async Task<IActionResult> Announcements(int id)
    {
        var member = await GetWorkspaceMemberAsync(id);
        if (member == null) return Forbid();

        return View(new CourseAnnouncementsViewModel
        {
            Course = member.Course,
            IsMentor = member.IsMentor,
            IsAdmin = member.IsAdmin,
            Announcements = await _announcements.GetByCourseId(id)
        });
    }

    public async Task<IActionResult> Marks(int id)
    {
        var member = await GetWorkspaceMemberAsync(id);
        if (member == null) return Forbid();

        var model = new CourseMarksViewModel
        {
            Course = member.Course,
            IsMentor = member.IsMentor,
            IsAdmin = member.IsAdmin
        };

        if (member.CanModerate)
        {
            model.ClassMarks = (await _enrollments.GetByCourseId(id))
                .Where(e => e.Status == EnrollmentStatuses.Enrolled);
        }
        else
        {
            var student = await _students.GetStudentByUserId(member.UserId);
            if (student == null) return Forbid();

            model.StudentMarks = (await _enrollments.GetByStudentId(student.StudentId))
                .FirstOrDefault(e => e.CourseId == id && e.Status == EnrollmentStatuses.Enrolled);
            if (model.StudentMarks == null) return Forbid();
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = RoleHomeRedirect.Mentor + "," + RoleHomeRedirect.Admin)]
    public async Task<IActionResult> SaveMarks(
        int courseId,
        int enrollmentId,
        string? sectionalMarks,
        string? midtermMarks,
        string? finalMarks)
    {
        var member = await GetWorkspaceMemberAsync(courseId);
        if (member == null || !member.CanModerate) return Forbid();

        var enrollment = await _enrollments.GetEnrollmentById(enrollmentId);
        if (enrollment == null || enrollment.CourseId != courseId || enrollment.Status != EnrollmentStatuses.Enrolled)
        {
            TempData["Error"] = "Marks can only be entered for enrolled students in this course.";
            return RedirectToAction(nameof(Marks), new { id = courseId });
        }

        if (!CourseMarks.TryParseOptional(sectionalMarks, CourseMarks.SectionalMax, out var sectional, out var sectionalError))
        {
            TempData["Error"] = $"Sectional: {sectionalError}";
            return RedirectToAction(nameof(Marks), new { id = courseId });
        }

        if (!CourseMarks.TryParseOptional(midtermMarks, CourseMarks.MidtermMax, out var midterm, out var midtermError))
        {
            TempData["Error"] = $"Midterm: {midtermError}";
            return RedirectToAction(nameof(Marks), new { id = courseId });
        }

        if (!CourseMarks.TryParseOptional(finalMarks, CourseMarks.FinalMax, out var final, out var finalError))
        {
            TempData["Error"] = $"Final term: {finalError}";
            return RedirectToAction(nameof(Marks), new { id = courseId });
        }

        await _enrollments.UpdateMarks(enrollmentId, sectional, midterm, final);
        TempData["Success"] = "Marks saved.";
        return RedirectToAction(nameof(Marks), new { id = courseId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = RoleHomeRedirect.Mentor + "," + RoleHomeRedirect.Admin)]
    public async Task<IActionResult> PostAnnouncement(int courseId, string title, string body)
    {
        var member = await GetWorkspaceMemberAsync(courseId);
        if (member == null || !member.CanModerate) return Forbid();

        title = (title ?? string.Empty).Trim();
        body = (body ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(title) || string.IsNullOrEmpty(body))
        {
            TempData["Error"] = "Title and announcement text are required.";
            return RedirectToAction(nameof(Announcements), new { id = courseId });
        }

        var saved = await _announcements.AddAnnouncement(new CourseAnnouncement
        {
            CourseId = courseId,
            MentorUserId = member.UserId,
            Title = title,
            Body = body,
            PostedAt = DateTime.UtcNow
        });

        await _hub.Clients.Group(CourseHub.GroupName(courseId)).SendAsync("ReceiveAnnouncement", new
        {
            saved.AnnouncementId,
            saved.CourseId,
            saved.Title,
            saved.Body,
            PostedAt = saved.PostedAt.ToString("o")
        });

        TempData["Success"] = "Announcement posted.";
        return RedirectToAction(nameof(Announcements), new { id = courseId });
    }

    private async Task<CourseMember?> GetWorkspaceMemberAsync(int courseId)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return null;

        var course = await _courses.GetCourseById(courseId);
        if (course == null) return null;

        var roles = await _userManager.GetRolesAsync(user);
        var member = await CourseMembership.ResolveAsync(course, user, roles, _students);
        if (member == null) return null;

        if (!member.CanModerate && !await CourseMembership.IsEnrolledStudentAsync(member, _students, _enrollments))
            return null;

        return member;
    }
}
