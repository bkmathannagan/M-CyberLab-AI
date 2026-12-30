using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using CyberLabAI.Application.Features.Auth.DTOs;
using CyberLabAI.Application.Features.Dashboard.DTOs;
using CyberLabAI.Application.Features.Labs.DTOs;
using CyberLabAI.Application.Features.Quizzes.DTOs;
using Microsoft.AspNetCore.Mvc.Testing;

namespace CyberLabAI.API.Tests;

[Collection("SharedSeededUsers")]
public sealed class QuizzesAndLabsIntegrationTests
{
    private const string SeedPassword = "CyberLab!SeedTest2026";

    [Fact]
    public async Task QuizzesAndPracticeLabsFlowUpdatesLiveDashboardAndProtectsSecrets()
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

        var instructorToken = await LoginAsync(client, "instructor@cyberlab.ai", SeedPassword);

        var studentEmail = $"quizlab.{Guid.NewGuid():N}@cyberlab.ai";
        var regResp = await client.PostAsJsonAsync("/api/v1/auth/register", new RegisterRequest
        {
            Email = studentEmail,
            Password = SeedPassword,
            ConfirmPassword = SeedPassword,
            FirstName = "Kavin",
            LastName = "Rajan"
        });
        Assert.Equal(HttpStatusCode.Created, regResp.StatusCode);
        var studentAuth = await regResp.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotNull(studentAuth);
        var studentToken = studentAuth.AccessToken;

        // 1. Verify seeded quizzes & labs exist
        using var quizzesReq = new HttpRequestMessage(HttpMethod.Get, "/api/v1/quizzes");
        quizzesReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", studentToken);
        var quizzesResp = await client.SendAsync(quizzesReq);
        Assert.Equal(HttpStatusCode.OK, quizzesResp.StatusCode);
        var quizzes = await quizzesResp.Content.ReadFromJsonAsync<QuizListItemDto[]>();
        Assert.NotNull(quizzes);
        Assert.True(quizzes.Length >= 2);

        using var labsReq = new HttpRequestMessage(HttpMethod.Get, "/api/v1/labs");
        labsReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", studentToken);
        var labsResp = await client.SendAsync(labsReq);
        Assert.Equal(HttpStatusCode.OK, labsResp.StatusCode);
        var labs = await labsResp.Content.ReadFromJsonAsync<PracticeLabListItemDto[]>();
        Assert.NotNull(labs);
        Assert.True(labs.Length >= 2);

        // 2. Instructor creates a custom quiz; verify public GET omits correctOption
        using var createQuizReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/quizzes");
        createQuizReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", instructorToken);
        createQuizReq.Content = JsonContent.Create(new CreateQuizRequest
        {
            Title = $"Crypto Quiz {Guid.NewGuid():N}"[..28],
            Description = "Verify cryptographic primitives.",
            Category = "Cryptography",
            Difficulty = "Beginner",
            PassingScorePercentage = 50,
            TimeLimitMinutes = 10,
            IsPublished = true,
            Questions =
            [
                new CreateQuizQuestionRequest
                {
                    OrderIndex = 1,
                    Prompt = "Which algorithm is a cryptographic hash function?",
                    OptionA = "SHA-256",
                    OptionB = "Base64",
                    OptionC = "ROT13",
                    OptionD = "ASCII",
                    CorrectOption = "A",
                    Explanation = "SHA-256 is a one-way cryptographic hash."
                },
                new CreateQuizQuestionRequest
                {
                    OrderIndex = 2,
                    Prompt = "Which comparison prevents timing side-channel leaks?",
                    OptionA = "String.Equals",
                    OptionB = "CryptographicOperations.FixedTimeEquals",
                    OptionC = "Regex.IsMatch",
                    OptionD = "IndexOf",
                    CorrectOption = "B",
                    Explanation = "Constant-time comparison prevents timing attacks."
                }
            ]
        });
        var createQuizResp = await client.SendAsync(createQuizReq);
        Assert.Equal(HttpStatusCode.Created, createQuizResp.StatusCode);
        var createdQuiz = await createQuizResp.Content.ReadFromJsonAsync<QuizDetailDto>();
        Assert.NotNull(createdQuiz);

        using var quizDetailReq = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/quizzes/{createdQuiz.Id}");
        quizDetailReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", studentToken);
        var quizDetailResp = await client.SendAsync(quizDetailReq);
        Assert.Equal(HttpStatusCode.OK, quizDetailResp.StatusCode);
        var rawQuizJson = await quizDetailResp.Content.ReadAsStringAsync();
        Assert.DoesNotContain("correctOption", rawQuizJson, StringComparison.OrdinalIgnoreCase);

        // 3. Student submits quiz answers (2/2 -> 100%, passed)
        var orderedQs = createdQuiz.Questions.OrderBy(q => q.OrderIndex).ToList();
        using var attemptReq = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/quizzes/{createdQuiz.Id}/attempts");
        attemptReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", studentToken);
        attemptReq.Content = JsonContent.Create(new SubmitQuizAttemptRequest
        {
            Answers =
            [
                new SubmitQuizAnswerItem { QuestionId = orderedQs[0].Id, SelectedOption = "A" },
                new SubmitQuizAnswerItem { QuestionId = orderedQs[1].Id, SelectedOption = "B" }
            ]
        });
        var attemptResp = await client.SendAsync(attemptReq);
        Assert.Equal(HttpStatusCode.Created, attemptResp.StatusCode);
        var attemptResult = await attemptResp.Content.ReadFromJsonAsync<QuizAttemptResultDto>();
        Assert.NotNull(attemptResult);
        Assert.Equal(2, attemptResult.CorrectAnswers);
        Assert.Equal(100, attemptResult.ScorePercentage);
        Assert.True(attemptResult.Passed);

        // 4. Instructor creates a custom practice lab; verify public GET omits expectedFlagHash
        const string expectedFlag = "CYBERLAB{zero-trust-verified}";
        using var createLabReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/labs");
        createLabReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", instructorToken);
        createLabReq.Content = JsonContent.Create(new CreatePracticeLabRequest
        {
            Title = $"IAM Audit Lab {Guid.NewGuid():N}"[..28],
            Summary = "Audit least-privilege IAM roles.",
            ScenarioMarkdown = "# Scenario\nVerify role bindings and submit the flag.",
            Category = "Cloud Security",
            Difficulty = "Intermediate",
            EstimatedMinutes = 20,
            IsPublished = true,
            Tasks =
            [
                new CreateLabTaskRequest
                {
                    OrderIndex = 1,
                    Title = "Inspect policy JSON",
                    Instructions = "Review wildcard actions.",
                    RequiresFlag = false,
                    Points = 30
                },
                new CreateLabTaskRequest
                {
                    OrderIndex = 2,
                    Title = "Submit audit flag",
                    Instructions = "Submit the verification flag.",
                    RequiresFlag = true,
                    ExpectedFlag = expectedFlag,
                    Points = 70
                }
            ]
        });
        var createLabResp = await client.SendAsync(createLabReq);
        Assert.Equal(HttpStatusCode.Created, createLabResp.StatusCode);
        var createdLab = await createLabResp.Content.ReadFromJsonAsync<PracticeLabDetailDto>();
        Assert.NotNull(createdLab);

        using var labDetailReq = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/labs/{createdLab.Id}");
        labDetailReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", studentToken);
        var labDetailResp = await client.SendAsync(labDetailReq);
        Assert.Equal(HttpStatusCode.OK, labDetailResp.StatusCode);
        var rawLabJson = await labDetailResp.Content.ReadAsStringAsync();
        Assert.DoesNotContain("expectedFlagHash", rawLabJson, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(expectedFlag, rawLabJson, StringComparison.OrdinalIgnoreCase);

        // 5. Student starts lab, completes checklist task, fails wrong flag (400), succeeds right flag (200)
        using var startLabReq = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/labs/{createdLab.Id}/start");
        startLabReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", studentToken);
        var startLabResp = await client.SendAsync(startLabReq);
        Assert.Equal(HttpStatusCode.Created, startLabResp.StatusCode);

        var orderedTasks = createdLab.Tasks.OrderBy(t => t.OrderIndex).ToList();

        using var task1Req = new HttpRequestMessage(
            HttpMethod.Post,
            $"/api/v1/labs/{createdLab.Id}/tasks/{orderedTasks[0].Id}/complete");
        task1Req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", studentToken);
        task1Req.Content = JsonContent.Create(new CompleteLabTaskRequest());
        var task1Resp = await client.SendAsync(task1Req);
        Assert.Equal(HttpStatusCode.OK, task1Resp.StatusCode);

        using var badFlagReq = new HttpRequestMessage(
            HttpMethod.Post,
            $"/api/v1/labs/{createdLab.Id}/tasks/{orderedTasks[1].Id}/complete");
        badFlagReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", studentToken);
        badFlagReq.Content = JsonContent.Create(new CompleteLabTaskRequest { Flag = "CYBERLAB{wrong}" });
        var badFlagResp = await client.SendAsync(badFlagReq);
        Assert.Equal(HttpStatusCode.BadRequest, badFlagResp.StatusCode);

        using var goodFlagReq = new HttpRequestMessage(
            HttpMethod.Post,
            $"/api/v1/labs/{createdLab.Id}/tasks/{orderedTasks[1].Id}/complete");
        goodFlagReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", studentToken);
        goodFlagReq.Content = JsonContent.Create(new CompleteLabTaskRequest { Flag = expectedFlag });
        var goodFlagResp = await client.SendAsync(goodFlagReq);
        Assert.Equal(HttpStatusCode.OK, goodFlagResp.StatusCode);
        var labDone = await goodFlagResp.Content.ReadFromJsonAsync<LabTaskCompletionResultDto>();
        Assert.NotNull(labDone);
        Assert.True(labDone.LabCompleted);
        Assert.Equal(100, labDone.ProgressPercentage);
        Assert.Equal(100, labDone.EarnedPoints);

        // 6. Verify live Dashboard reflects both Quiz & Lab completion
        using var dashReq = new HttpRequestMessage(HttpMethod.Get, "/api/v1/dashboard");
        dashReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", studentToken);
        var dashResp = await client.SendAsync(dashReq);
        Assert.Equal(HttpStatusCode.OK, dashResp.StatusCode);
        var dashboard = await dashResp.Content.ReadFromJsonAsync<DashboardSummaryResponse>();
        Assert.NotNull(dashboard);
        Assert.Equal(1, dashboard.LearningProgress.CompletedLabsCount);
        Assert.True(dashboard.LearningProgress.TotalLabsCount >= 3);
        Assert.Equal(100, dashboard.LearningProgress.AverageQuizScore);
        Assert.Equal(1, dashboard.LearningProgress.CompletedQuizzesCount);
        Assert.Contains(dashboard.RecentActivities, a => a.Type == "lab");
        Assert.Contains(dashboard.RecentActivities, a => a.Type == "quiz");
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
}
