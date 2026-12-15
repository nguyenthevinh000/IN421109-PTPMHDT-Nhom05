namespace CourseReg.Infrastructure.Enrollments;

public class QrSettings
{
    public const string SectionName = "QrSettings";

    public string Secret { get; set; } = string.Empty;
    public int ExpiryMinutes { get; set; } = 15;
}
