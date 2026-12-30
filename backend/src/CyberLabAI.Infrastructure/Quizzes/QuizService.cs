using CyberLabAI.Application.Common.Interfaces;
using CyberLabAI.Application.Common.Models;
using CyberLabAI.Application.Features.Quizzes.DTOs;
using CyberLabAI.Domain.Entities;
using CyberLabAI.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CyberLabAI.Infrastructure.Quizzes;

public sealed class QuizService(
    CyberLabDbContext dbContext,
    IDateTimeProvider dateTimeProvider) : IQuizService
{
    public async Task<ServiceResult<IReadOnlyCollection<QuizListItemDto>>> GetQuizzesAsync(
        Guid userId,
        string? difficulty,
        bool includeUnpublished,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Quizzes
            .AsNoTracking()
            .Include(q => q.Questions)
            .AsQueryable();

        if (!includeUnpublished)
        {
            query = query.Where(q => q.IsPublished);
        }

        if (!string.IsNullOrWhiteSpace(difficulty))
        {
            var diff = difficulty.Trim();
            query = query.Where(q => q.Difficulty == diff);
        }

        var quizzes = await query
            .OrderByDescending(q => q.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        var quizIds = quizzes.Select(q => q.Id).ToArray();

        var userAttempts = await dbContext.QuizAttempts
            .AsNoTracking()
            .Where(a => a.UserId == userId && quizIds.Contains(a.QuizId))
            .ToListAsync(cancellationToken);

        var attemptsByQuiz = userAttempts.GroupBy(a => a.QuizId)
            .ToDictionary(g => g.Key, g => g.ToArray());

        var items = quizzes.Select(quiz =>
        {
            var attempts = attemptsByQuiz.GetValueOrDefault(quiz.Id) ?? [];
            double? bestScore = attempts.Length > 0 ? attempts.Max(a => a.ScorePercentage) : null;
            var hasPassed = attempts.Any(a => a.Passed);

            return new QuizListItemDto(
                quiz.Id,
                quiz.CourseId,
                quiz.Title,
                quiz.Description,
                quiz.Category,
                quiz.Difficulty,
                quiz.PassingScorePercentage,
                quiz.TimeLimitMinutes,
                quiz.Questions.Count,
                attempts.Length,
                bestScore,
                hasPassed);
        }).ToArray();

        return ServiceResult<IReadOnlyCollection<QuizListItemDto>>.Success(items);
    }

    public async Task<ServiceResult<QuizDetailDto>> GetByIdAsync(
        Guid quizId,
        Guid userId,
        bool isStaff,
        CancellationToken cancellationToken = default)
    {
        var quiz = await dbContext.Quizzes
            .AsNoTracking()
            .Include(q => q.Questions)
            .FirstOrDefaultAsync(q => q.Id == quizId, cancellationToken);

        if (quiz is null || (!quiz.IsPublished && !isStaff))
        {
            return ServiceResult<QuizDetailDto>.Failure(404, "quiz_not_found", "Quiz could not be found.");
        }

        var recentAttempts = await dbContext.QuizAttempts
            .AsNoTracking()
            .Where(a => a.QuizId == quizId && a.UserId == userId)
            .OrderByDescending(a => a.SubmittedAtUtc)
            .Take(5)
            .Select(a => new QuizAttemptSummaryDto(
                a.Id,
                a.CorrectAnswers,
                a.TotalQuestions,
                a.ScorePercentage,
                a.Passed,
                a.SubmittedAtUtc))
            .ToListAsync(cancellationToken);

        // CorrectOption is intentionally omitted from public quiz GET responses.
        var questions = quiz.Questions
            .OrderBy(q => q.OrderIndex)
            .Select(q => new QuizQuestionPublicDto(
                q.Id,
                q.OrderIndex,
                q.Prompt,
                q.OptionA,
                q.OptionB,
                q.OptionC,
                q.OptionD))
            .ToArray();

        var detail = new QuizDetailDto(
            quiz.Id,
            quiz.CourseId,
            quiz.Title,
            quiz.Description,
            quiz.Category,
            quiz.Difficulty,
            quiz.PassingScorePercentage,
            quiz.TimeLimitMinutes,
            questions,
            recentAttempts);

        return ServiceResult<QuizDetailDto>.Success(detail);
    }

    public async Task<ServiceResult<QuizDetailDto>> CreateQuizAsync(
        Guid instructorId,
        CreateQuizRequest request,
        CancellationToken cancellationToken = default)
    {
        var quiz = new Quiz
        {
            CourseId = request.CourseId,
            Title = request.Title.Trim(),
            Description = request.Description.Trim(),
            Category = request.Category.Trim(),
            Difficulty = request.Difficulty.Trim(),
            PassingScorePercentage = request.PassingScorePercentage,
            TimeLimitMinutes = request.TimeLimitMinutes,
            IsPublished = request.IsPublished,
            InstructorId = instructorId,
            Questions = request.Questions.Select((q, index) => new QuizQuestion
            {
                Prompt = q.Prompt.Trim(),
                OptionA = q.OptionA.Trim(),
                OptionB = q.OptionB.Trim(),
                OptionC = q.OptionC.Trim(),
                OptionD = q.OptionD.Trim(),
                CorrectOption = q.CorrectOption.Trim().ToUpperInvariant(),
                Explanation = q.Explanation.Trim(),
                OrderIndex = q.OrderIndex > 0 ? q.OrderIndex : index + 1
            }).ToList()
        };

        dbContext.Quizzes.Add(quiz);
        await dbContext.SaveChangesAsync(cancellationToken);

        var created = await GetByIdAsync(quiz.Id, instructorId, isStaff: true, cancellationToken);
        return created.Succeeded && created.Data is not null
            ? ServiceResult<QuizDetailDto>.Success(created.Data, statusCode: 201)
            : created;
    }

    public async Task<ServiceResult<QuizAttemptResultDto>> SubmitAttemptAsync(
        Guid quizId,
        Guid userId,
        SubmitQuizAttemptRequest request,
        CancellationToken cancellationToken = default)
    {
        var quiz = await dbContext.Quizzes
            .AsNoTracking()
            .Include(q => q.Questions)
            .FirstOrDefaultAsync(q => q.Id == quizId && q.IsPublished, cancellationToken);

        if (quiz is null)
        {
            return ServiceResult<QuizAttemptResultDto>.Failure(404, "quiz_not_found", "Published quiz could not be found.");
        }

        if (quiz.Questions.Count == 0)
        {
            return ServiceResult<QuizAttemptResultDto>.Failure(400, "quiz_empty", "This quiz has no questions.");
        }

        var answerMap = request.Answers
            .GroupBy(a => a.QuestionId)
            .ToDictionary(g => g.Key, g => g.Last().SelectedOption.Trim().ToUpperInvariant());

        var review = new List<QuestionReviewDto>(quiz.Questions.Count);
        var correctCount = 0;

        foreach (var question in quiz.Questions.OrderBy(q => q.OrderIndex))
        {
            var selected = answerMap.GetValueOrDefault(question.Id, string.Empty);
            var isCorrect = string.Equals(selected, question.CorrectOption, StringComparison.OrdinalIgnoreCase);
            if (isCorrect)
            {
                correctCount++;
            }

            review.Add(new QuestionReviewDto(
                question.Id,
                selected,
                question.CorrectOption,
                isCorrect,
                question.Explanation));
        }

        var totalQuestions = quiz.Questions.Count;
        var scorePercentage = Math.Round(correctCount * 100.0 / totalQuestions, 1);
        var passed = scorePercentage >= quiz.PassingScorePercentage;
        var submittedAtUtc = dateTimeProvider.UtcNow;

        var attempt = new QuizAttempt
        {
            QuizId = quiz.Id,
            UserId = userId,
            CorrectAnswers = correctCount,
            TotalQuestions = totalQuestions,
            ScorePercentage = scorePercentage,
            Passed = passed,
            SubmittedAtUtc = submittedAtUtc
        };

        dbContext.QuizAttempts.Add(attempt);
        await dbContext.SaveChangesAsync(cancellationToken);

        return ServiceResult<QuizAttemptResultDto>.Success(
            new QuizAttemptResultDto(
                attempt.Id,
                quiz.Id,
                correctCount,
                totalQuestions,
                scorePercentage,
                passed,
                submittedAtUtc,
                review),
            statusCode: 201);
    }
}
