namespace CoursePortal.Models.ViewModels;

public class CourseChatViewModel
{
    public Course Course { get; set; } = null!;
    public bool IsMentor { get; set; }
    public bool IsAdmin { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public string CurrentUserId { get; set; } = string.Empty;
    public IEnumerable<CourseMessage> Messages { get; set; } = [];
}
