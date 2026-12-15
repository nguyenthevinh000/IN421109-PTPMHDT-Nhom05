using CourseReg.Domain.Entities;

namespace CourseReg.Domain.Rules;

public static class PrerequisiteChecker
{
    public const decimal MinimumPassingScore = 4.0m;

    public static bool AreMet(
        Course course,
        IEnumerable<CompletedCourse> completedCourses,
        decimal minimumPassingScore = MinimumPassingScore)
    {
        ArgumentNullException.ThrowIfNull(course);
        ArgumentNullException.ThrowIfNull(completedCourses);

        if (course.Prerequisites.Count == 0)
            return true;

        var passedCourseIds = completedCourses
            .Where(c => c.Score >= minimumPassingScore)
            .Select(c => c.CourseId)
            .ToHashSet();

        return course.Prerequisites.All(p => passedCourseIds.Contains(p.PrerequisiteCourseId));
    }
}
