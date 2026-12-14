namespace CourseReg.Domain.Entities;

public class CoursePrerequisite
{
    public Guid CourseId { get; private set; }
    public Guid PrerequisiteCourseId { get; private set; }

    private CoursePrerequisite() { }

    internal CoursePrerequisite(Guid courseId, Guid prerequisiteCourseId)
    {
        CourseId = courseId;
        PrerequisiteCourseId = prerequisiteCourseId;
    }
}
