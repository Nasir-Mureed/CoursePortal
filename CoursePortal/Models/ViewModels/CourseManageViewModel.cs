namespace CoursePortal.Models.ViewModels;

public class CourseManageViewModel
{
    public Course Course { get; set; } = null!;
    public IEnumerable<EnrollmentDetails> PendingRequests { get; set; } = [];
    public IEnumerable<EnrollmentDetails> EnrolledStudents { get; set; } = [];
    public IEnumerable<Student> StudentsToAdd { get; set; } = [];
}
