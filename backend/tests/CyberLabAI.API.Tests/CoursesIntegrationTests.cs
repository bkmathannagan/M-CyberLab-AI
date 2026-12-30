using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using CyberLabAI.Application.Features.Auth.DTOs;
using CyberLabAI.Application.Features.Courses.DTOs;
using CyberLabAI.Application.Features.Dashboard.DTOs;
using Microsoft.AspNetCore.Mvc.Testing;

namespace CyberLabAI.API.Tests;

[Collection("SharedSeededUsers")]
public sealed class CoursesIntegrationTests
{
    private const string SeedPassword = "CyberLab!SeedTest2026";

    [Fact]
    public async Task InstructorCrudStudentEnrollmentLessonProgressAndDashboardMetricsWorkEndToEnd()
    {
        await using var factory = new CyberLabApiFactory(
            strictPermitLimit: 100,
            enableDefaultUserSeeding: true,
            defaultSeedPassword: SeedPassword);

        await factory.InitializeDatabaseAsync();

        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            HandleCookies = false
        });

        // Login as Instructor & Student
        var instructorToken = await LoginAsync(client, "instructor@cyberlab.ai", SeedPassword);
        var studentEmail = $"learner.{Guid.NewGuid():N}@cyberlab.ai";
        var studentRegResp = await client.PostAsJsonAsync("/api/v1/auth/register", new RegisterRequest
        {
            Email = studentEmail,
            Password = SeedPassword,
            ConfirmPassword = SeedPassword,
            FirstName = "Course",
            LastName = "Learner"
        });
        Assert.Equal(HttpStatusCode.Created, studentRegResp.StatusCode);
        var studentAuth = await studentRegResp.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotNull(studentAuth);
        var studentToken = studentAuth.AccessToken;

        // 1. PublicUser/Student cannot create a course (403 Forbidden)
        using var forbiddenCreate = new HttpRequestMessage(HttpMethod.Post, "/api/v1/courses");
        forbiddenCreate.Headers.Authorization = new AuthenticationHeaderValue("Bearer", studentToken);
        forbiddenCreate.Content = JsonContent.Create(new CreateCourseRequest
        {
            Title = "Unauthorized Course",
            Summary = "Should fail",
            Description = "Should fail",
            Category = "Test",
            Difficulty = "Beginner",
            EstimatedDurationMinutes = 30
        });
        var forbiddenResp = await client.SendAsync(forbiddenCreate);
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenResp.StatusCode);

        // 2. Instructor creates a new course
        using var createCourseReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/courses");
        createCourseReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", instructorToken);
        createCourseReq.Content = JsonContent.Create(new CreateCourseRequest
        {
            Title = $"Threat Modeling {Guid.NewGuid():N}"[..32],
            Summary = "STRIDE and attack trees.",
            Description = "Practical threat modeling methodology for engineering teams.",
            Category = "Security Architecture",
            Difficulty = "Intermediate",
            EstimatedDurationMinutes = 90,
            IsPublished = true
        });
        var createCourseResp = await client.SendAsync(createCourseReq);
        Assert.Equal(HttpStatusCode.Created, createCourseResp.StatusCode);
        var createdCourse = await createCourseResp.Content.ReadFromJsonAsync<CourseDetailDto>();
        Assert.NotNull(createdCourse);

        // 3. Instructor adds 2 lessons
        var lesson1 = await AddLessonAsync(client, instructorToken, createdCourse.Id, "STRIDE Basics", 1);
        var lesson2 = await AddLessonAsync(client, instructorToken, createdCourse.Id, "Attack Trees", 2);

        // 4. Student lists catalog and enrolls
        using var catalogReq = new HttpRequestMessage(HttpMethod.Get, "/api/v1/courses");
        catalogReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", studentToken);
        var catalogResp = await client.SendAsync(catalogReq);
        Assert.Equal(HttpStatusCode.OK, catalogResp.StatusCode);
        var catalog = await catalogResp.Content.ReadFromJsonAsync<CourseListItemDto[]>();
        Assert.NotNull(catalog);
        Assert.Contains(catalog, c => c.Id == createdCourse.Id && c.LessonCount == 2);

        using var enrollReq = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/courses/{createdCourse.Id}/enroll");
        enrollReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", studentToken);
        var enrollResp = await client.SendAsync(enrollReq);
        Assert.Equal(HttpStatusCode.Created, enrollResp.StatusCode);

        // 5. Student completes lesson 1 -> 50% progress
        using var prog1Req = new HttpRequestMessage(
            HttpMethod.Put,
            $"/api/v1/courses/{createdCourse.Id}/lessons/{lesson1.Id}/progress");
        prog1Req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", studentToken);
        prog1Req.Content = JsonContent.Create(new UpdateLessonProgressRequest { IsCompleted = true });
        var prog1Resp = await client.SendAsync(prog1Req);
        Assert.Equal(HttpStatusCode.OK, prog1Resp.StatusCode);
        var prog1 = await prog1Resp.Content.ReadFromJsonAsync<LessonProgressResponse>();
        Assert.NotNull(prog1);
        Assert.Equal(50, prog1.CourseProgressPercentage);
        Assert.False(prog1.CourseCompleted);

        // 6. Dashboard reflects live progress (1 enrolled, 1/2 lessons, 50% overall)
        using var dashReq = new HttpRequestMessage(HttpMethod.Get, "/api/v1/dashboard");
        dashReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", studentToken);
        var dashResp = await client.SendAsync(dashReq);
        Assert.Equal(HttpStatusCode.OK, dashResp.StatusCode);
        var dash = await dashResp.Content.ReadFromJsonAsync<DashboardSummaryResponse>();
        Assert.NotNull(dash);
        Assert.Equal(1, dash.LearningProgress.EnrolledCoursesCount);
        Assert.Equal(1, dash.LearningProgress.CompletedLessonsCount);
        Assert.Equal(2, dash.LearningProgress.TotalLessonsCount);
        Assert.True(dash.LearningProgress.OverallPercentage > 0);
        Assert.Contains(dash.EnrolledCourses, c => c.Id == createdCourse.Id && c.ProgressPercentage == 50);

        // 7. Student completes lesson 2 -> 100% & CourseCompleted
        using var prog2Req = new HttpRequestMessage(
            HttpMethod.Put,
            $"/api/v1/courses/{createdCourse.Id}/lessons/{lesson2.Id}/progress");
        prog2Req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", studentToken);
        prog2Req.Content = JsonContent.Create(new UpdateLessonProgressRequest { IsCompleted = true });
        var prog2Resp = await client.SendAsync(prog2Req);
        Assert.Equal(HttpStatusCode.OK, prog2Resp.StatusCode);
        var prog2 = await prog2Resp.Content.ReadFromJsonAsync<LessonProgressResponse>();
        Assert.NotNull(prog2);
        Assert.Equal(100, prog2.CourseProgressPercentage);
        Assert.True(prog2.CourseCompleted);

        // 8. Cleanup: Instructor deletes test course
        using var deleteReq = new HttpRequestMessage(HttpMethod.Delete, $"/api/v1/courses/{createdCourse.Id}");
        deleteReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", instructorToken);
        var deleteResp = await client.SendAsync(deleteReq);
        Assert.Equal(HttpStatusCode.NoContent, deleteResp.StatusCode);
    }

    private static async Task<string> LoginAsync(HttpClient client, string email, string password)
    {
        var resp = await client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest
        {
            Email = email,
            Password = password
        });
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var auth = await resp.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotNull(auth);
        return auth.AccessToken;
    }

    private static async Task<LessonDto> AddLessonAsync(
        HttpClient client,
        string token,
        Guid courseId,
        string title,
        int orderIndex)
    {
        using var req = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/courses/{courseId}/lessons");
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        req.Content = JsonContent.Create(new CreateLessonRequest
        {
            Title = title,
            Summary = $"Summary for {title}",
            ContentMarkdown = $"# {title}\nDetailed security content.",
            OrderIndex = orderIndex,
            EstimatedMinutes = 25,
            IsPublished = true
        });
        var resp = await client.SendAsync(req);
        Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
        var lesson = await resp.Content.ReadFromJsonAsync<LessonDto>();
        Assert.NotNull(lesson);
        return lesson;
    }
}
