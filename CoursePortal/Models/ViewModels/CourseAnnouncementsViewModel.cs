namespace CoursePortal.Models.ViewModels;

public class CourseAnnouncementsViewModel
{
    public Course Course { get; set; } = null!;
    public bool IsMentor { get; set; }
    public bool IsAdmin { get; set; }
    public IEnumerable<CourseAnnouncement> Announcements { get; set; } = [];
}
