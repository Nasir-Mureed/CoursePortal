namespace CoursePortal.Models.Interfaces;

public interface IEnrollmentRepository
{
    Task<IEnumerable<EnrollmentDetails>> GetAllEnrollments();
    Task<IEnumerable<EnrollmentDetails>> GetByStudentId(int studentId);
    Task<IEnumerable<EnrollmentDetails>> GetByCourseId(int courseId);
    Task<Enrollment?> GetEnrollmentById(int id);
    Task<Enrollment?> GetByStudentAndCourse(int studentId, int courseId);
    Task<bool> IsEnrolled(int studentId, int courseId);
    Task AddEnrollment(Enrollment enrollment);
    Task UpdateEnrollment(Enrollment enrollment);
    Task UpdateMarks(int enrollmentId, double? sectionalMarks, double? midtermMarks, double? finalMarks);
    Task DeleteEnrollment(int id);
}
