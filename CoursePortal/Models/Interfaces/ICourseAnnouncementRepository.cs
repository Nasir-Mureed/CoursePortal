namespace CoursePortal.Models.Interfaces;

public interface ICourseAnnouncementRepository
{
    Task<IEnumerable<CourseAnnouncement>> GetByCourseId(int courseId);
    Task<IEnumerable<CourseAnnouncement>> GetAll();
    Task<int> CountAll();
    Task<CourseAnnouncement> AddAnnouncement(CourseAnnouncement announcement);
}
