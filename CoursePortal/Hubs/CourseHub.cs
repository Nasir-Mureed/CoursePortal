using CoursePortal.Helpers;
using CoursePortal.Models;
using CoursePortal.Models.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.SignalR;

namespace CoursePortal.Hubs;

[Authorize]
public class CourseHub : Hub
{
    public const int MaxMessageLength = 2000;

    private readonly ICourseRepository _courses;
    private readonly IStudentRepository _students;
    private readonly IEnrollmentRepository _enrollments;
    private readonly ICourseMessageRepository _messages;
    private readonly UserManager<IdentityUser> _userManager;

    public CourseHub(
        ICourseRepository courses,
        IStudentRepository students,
        IEnrollmentRepository enrollments,
        ICourseMessageRepository messages,
        UserManager<IdentityUser> userManager)
    {
        _courses = courses;
        _students = students;
        _enrollments = enrollments;
        _messages = messages;
        _userManager = userManager;
    }

    public static string GroupName(int courseId) => $"course-{courseId}";

    public async Task JoinCourse(int courseId)
    {
        var member = await RequireMemberAsync(courseId);
        await Groups.AddToGroupAsync(Context.ConnectionId, GroupName(courseId));
        await Clients.Caller.SendAsync("JoinedCourse", courseId, member.DisplayName);
    }

    public async Task SendMessage(int courseId, string body)
    {
        var member = await RequireMemberAsync(courseId);
        var text = (body ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(text))
            throw new HubException("Message cannot be empty.");
        if (text.Length > MaxMessageLength)
            throw new HubException($"Message cannot exceed {MaxMessageLength} characters.");

        var saved = await _messages.AddMessage(new CourseMessage
        {
            CourseId = courseId,
            SenderUserId = member.UserId,
            SenderName = member.DisplayName,
            SenderRole = member.Role,
            Body = text,
            SentAt = DateTime.UtcNow
        });

        await Clients.Group(GroupName(courseId)).SendAsync("ReceiveMessage", new
        {
            saved.MessageId,
            saved.CourseId,
            saved.SenderUserId,
            saved.SenderName,
            saved.SenderRole,
            saved.Body,
            SentAt = saved.SentAt.ToString("o")
        });
    }

    private async Task<CourseMember> RequireMemberAsync(int courseId)
    {
        var user = await _userManager.GetUserAsync(Context.User!);
        if (user == null)
            throw new HubException("You must be signed in.");

        var course = await _courses.GetCourseById(courseId);
        if (course == null)
            throw new HubException("Course not found.");

        var roles = await _userManager.GetRolesAsync(user);
        var member = await CourseMembership.ResolveAsync(course, user, roles, _students);
        if (member == null)
            throw new HubException("You cannot access this course.");

        if (!member.CanModerate && !await CourseMembership.IsEnrolledStudentAsync(member, _students, _enrollments))
            throw new HubException("Only enrolled students can join this course.");

        return member;
    }
}
