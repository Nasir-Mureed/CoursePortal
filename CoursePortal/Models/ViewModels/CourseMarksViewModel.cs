namespace CoursePortal.Models.ViewModels;

public class CourseMarksViewModel
{
    public Course Course { get; set; } = null!;
    public bool IsMentor { get; set; }
    public bool IsAdmin { get; set; }
    public bool CanEdit => IsMentor || IsAdmin;
    public EnrollmentDetails? StudentMarks { get; set; }
    public IEnumerable<EnrollmentDetails> ClassMarks { get; set; } = [];
}
