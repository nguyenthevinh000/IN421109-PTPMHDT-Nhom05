using CourseReg.Domain.Entities;
using CourseReg.Domain.Exceptions;

namespace CourseReg.Domain.Rules;

public record EnrollmentRuleContext(
    RegistrationPeriod Period,
    CourseSection Section,
    Course Course,
    Guid StudentId,
    int RegisteredCount,
    bool HasScheduleConflict,
    bool PrerequisitesMet,
    bool AlreadyRegisteredForCourse,
    DateTime Now);

public interface IEnrollmentRule
{
    bool AppliesToWaitlist => true;
    void Validate(EnrollmentRuleContext context);
}

public class RegistrationPeriodOpenRule : IEnrollmentRule
{
    public void Validate(EnrollmentRuleContext context)
    {
        if (context.Now < context.Period.StartsAt || context.Now > context.Period.EndsAt)
            throw new DomainException("The registration period is not open.");
    }
}

public class SectionCapacityRule : IEnrollmentRule
{
    public bool AppliesToWaitlist => false;

    public void Validate(EnrollmentRuleContext context)
    {
        if (context.RegisteredCount >= context.Section.Capacity)
            throw new DomainException("The course section is full.");
    }
}

public class ScheduleConflictRule : IEnrollmentRule
{
    public void Validate(EnrollmentRuleContext context)
    {
        if (context.HasScheduleConflict)
            throw new DomainException("The course section conflicts with an existing registration.");
    }
}

public class PrerequisiteRule : IEnrollmentRule
{
    public const decimal MinimumPassingScore = PrerequisiteChecker.MinimumPassingScore;

    public void Validate(EnrollmentRuleContext context)
    {
        if (!context.PrerequisitesMet)
            throw new DomainException("The student has not completed all prerequisite courses with a passing score.");
    }
}

public class DuplicateCourseRule : IEnrollmentRule
{
    public void Validate(EnrollmentRuleContext context)
    {
        if (context.AlreadyRegisteredForCourse)
            throw new DomainException("The student is already registered for this course in the registration period.");
    }
}
