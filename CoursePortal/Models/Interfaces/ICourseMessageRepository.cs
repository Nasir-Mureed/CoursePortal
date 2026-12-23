namespace CoursePortal.Models.Interfaces;

public interface ICourseMessageRepository
{
    Task<IEnumerable<CourseMessage>> GetByCourseId(int courseId);
    Task<IEnumerable<CourseMessage>> GetRecent(int take);
    Task<int> CountAll();
    Task<CourseMessage> AddMessage(CourseMessage message);
}
