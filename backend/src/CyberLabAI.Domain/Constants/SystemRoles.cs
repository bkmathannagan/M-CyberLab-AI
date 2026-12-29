namespace CyberLabAI.Domain.Constants;

/// <summary>
/// Canonical system roles seeded by the CyberLab AI database initializer.
/// </summary>
public static class SystemRoles
{
    public const string SuperAdmin = "SuperAdmin";
    public const string Admin = "Admin";
    public const string Instructor = "Instructor";
    public const string Student = "Student";
    public const string Professional = "Professional";
    public const string PublicUser = "PublicUser";

    public static readonly IReadOnlyList<(string Name, string Description)> All =
    [
        (SuperAdmin, "Unrestricted platform super administrator."),
        (Admin, "Platform administrator managing users, roles, and system settings."),
        (Instructor, "Course and lab instructor managing educational content and learners."),
        (Student, "Enrolled learner accessing coursework and guided labs."),
        (Professional, "Industry practitioner accessing professional training tracks."),
        (PublicUser, "Standard registered user with public-tier platform access.")
    ];
}
