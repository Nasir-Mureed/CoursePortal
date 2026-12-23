using CoursePortal.Models;
using CoursePortal.Models.Interfaces;
using Microsoft.AspNetCore.Identity;

namespace CoursePortal.Helpers;

public class CourseMember
{
    public Course Course { get; set; } = null!;
    public string UserId { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public bool IsMentor { get; set; }
    public bool IsAdmin { get; set; }
    public bool CanModerate => IsMentor || IsAdmin;
}

public static class CourseMembership
{
    public static async Task<CourseMember?> ResolveAsync(
        Course course,
        IdentityUser user,
        IList<string> roles,
        IStudentRepository students)
    {
        if (roles.Contains(RoleHomeRedirect.Admin))
        {
            return new CourseMember
            {
                Course = course,
                UserId = user.Id,
                DisplayName = user.Email ?? user.UserName ?? "Admin",
                Role = RoleHomeRedirect.Admin,
                IsMentor = false,
                IsAdmin = true
            };
        }

        if (roles.Contains(RoleHomeRedirect.Mentor)
            && string.Equals(course.MentorUserId, user.Id, StringComparison.Ordinal))
        {
            return new CourseMember
            {
                Course = course,
                UserId = user.Id,
                DisplayName = user.Email ?? user.UserName ?? "Mentor",
                Role = RoleHomeRedirect.Mentor,
                IsMentor = true
            };
        }

        if (roles.Contains(RoleHomeRedirect.Student))
        {
            var student = await students.GetStudentByUserId(user.Id);
            if (student == null)
                return null;

            var name = $"{student.FirstName} {student.LastName}".Trim();
            return new CourseMember
            {
                Course = course,
                UserId = user.Id,
                DisplayName = string.IsNullOrWhiteSpace(name) ? (student.Email ?? "Student") : name,
                Role = RoleHomeRedirect.Student,
                IsMentor = false
            };
        }

        return null;
    }

    public static async Task<bool> IsEnrolledStudentAsync(
        CourseMember member,
        IStudentRepository students,
        IEnrollmentRepository enrollments)
    {
        if (member.CanModerate)
            return true;

        var student = await students.GetStudentByUserId(member.UserId);
        if (student == null)
            return false;

        return await enrollments.IsEnrolled(student.StudentId, member.Course.CourseId);
    }
}
