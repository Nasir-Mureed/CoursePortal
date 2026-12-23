namespace CoursePortal.Models;

public class CourseAnnouncement
{
    public int AnnouncementId { get; set; }
    public int CourseId { get; set; }
    public string MentorUserId { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public DateTime PostedAt { get; set; }
}
