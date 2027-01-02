namespace Daedalus.Training;

using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.Json;
using Dalamud.Plugin.Services;
using Daedalus.Localization;
using Daedalus.Services.Training;

public sealed class TrainingDataRegistry
{
    private const string DefaultLanguage = "en";

    private static readonly string[] JobPrefixes = new[]
    {
        "whm", "sch", "ast", "sge",
        "pld", "war", "drk", "gnb",
        "drg", "nin", "sam", "mnk", "rpr", "vpr",
        "mch", "brd", "dnc",
        "blm", "smn", "rdm", "pct",
    };

    private readonly Dictionary<string, LessonDefinition[]> lessonsByJob = new();
    private readonly Dictionary<string, QuizDefinition[]> quizzesByJob = new();
    private readonly Dictionary<string, LessonDefinition> lessonsById = new();
    private readonly Dictionary<string, QuizDefinition> quizzesById = new();
    private readonly Dictionary<string, QuizDefinition> quizzesByLessonId = new();

    private readonly IPluginLog log;
    private string currentLanguage = DefaultLanguage;

    public TrainingDataRegistry(IPluginLog log)
    {
        this.log = log;
        LoadAllData();
    }

    /// <summary>Setting it reloads all content, falling back to English.</summary>
    public string CurrentLanguage
    {
        get => this.currentLanguage;
        set
        {
            if (this.currentLanguage != value)
            {
                this.currentLanguage = value;
                ReloadAllData();
            }
        }
    }

    public void ReloadAllData()
    {
        this.lessonsByJob.Clear();
        this.quizzesByJob.Clear();
        this.lessonsById.Clear();
        this.quizzesById.Clear();
        this.quizzesByLessonId.Clear();

        LoadAllData();
    }

    private void LoadAllData()
    {
        var assembly = Assembly.GetExecutingAssembly();

        foreach (var job in JobPrefixes)
        {
            LoadLessonsForJob(assembly, job);
            LoadQuizzesForJob(assembly, job);
        }

        this.log.Information(
            "TrainingDataRegistry loaded: {LessonCount} lessons, {QuizCount} quizzes across {JobCount} jobs (language: {Language})",
            this.lessonsById.Count,
            this.quizzesById.Count,
            JobPrefixes.Length,
            this.currentLanguage);
    }

    /// <summary>Tries the current language, then English.</summary>
    private Stream? GetLocalizedResourceStream(Assembly assembly, string category, string jobPrefix)
    {
        var localizedResourceName = $"Daedalus.Training.Data.{category}.{this.currentLanguage}.{jobPrefix}.json";
        var stream = assembly.GetManifestResourceStream(localizedResourceName);

        if (stream != null)
        {
            return stream;
        }

        if (this.currentLanguage != DefaultLanguage)
        {
            var englishResourceName = $"Daedalus.Training.Data.{category}.{DefaultLanguage}.{jobPrefix}.json";
            stream = assembly.GetManifestResourceStream(englishResourceName);

            if (stream != null)
            {
                this.log.Debug("Using English fallback for {Category}/{Job} (no {Language} translation)", category, jobPrefix, this.currentLanguage);
            }
        }

        return stream;
    }

    private void LoadLessonsForJob(Assembly assembly, string jobPrefix)
    {
        using var stream = GetLocalizedResourceStream(assembly, "Lessons", jobPrefix);
        if (stream == null)
        {
            this.log.Warning("Lesson resource not found for {Job} (tried {Language} and {Fallback})", jobPrefix, this.currentLanguage, DefaultLanguage);
            this.lessonsByJob[jobPrefix] = Array.Empty<LessonDefinition>();
            return;
        }

        try
        {
            using var reader = new StreamReader(stream);
            var json = reader.ReadToEnd();
            var data = JsonSerializer.Deserialize<LessonFileSchema>(json);

            if (data?.Lessons == null)
            {
                this.log.Warning("Failed to deserialize lessons for {Job}", jobPrefix);
                this.lessonsByJob[jobPrefix] = Array.Empty<LessonDefinition>();
                return;
            }

            var lessons = new List<LessonDefinition>();
            foreach (var lessonJson in data.Lessons)
            {
                var lesson = new LessonDefinition
                {
                    LessonId = lessonJson.LessonId,
                    JobPrefix = data.JobPrefix,
                    Title = lessonJson.Title,
                    Description = lessonJson.Description,
                    LessonNumber = lessonJson.LessonNumber,
                    Prerequisites = lessonJson.Prerequisites,
                    ConceptsCovered = lessonJson.ConceptsCovered,
                    KeyPoints = lessonJson.KeyPoints,
                    RelatedAbilities = lessonJson.RelatedAbilities,
                    Tips = lessonJson.Tips,
                };

                lessons.Add(lesson);
                this.lessonsById[lesson.LessonId] = lesson;
            }

            this.lessonsByJob[jobPrefix] = lessons.ToArray();
        }
        catch (Exception ex)
        {
            this.log.Error(ex, "Error loading lessons for {Job}", jobPrefix);
            this.lessonsByJob[jobPrefix] = Array.Empty<LessonDefinition>();
        }
    }

    private void LoadQuizzesForJob(Assembly assembly, string jobPrefix)
    {
        using var stream = GetLocalizedResourceStream(assembly, "Quizzes", jobPrefix);
        if (stream == null)
        {
            this.log.Warning("Quiz resource not found for {Job} (tried {Language} and {Fallback})", jobPrefix, this.currentLanguage, DefaultLanguage);
            this.quizzesByJob[jobPrefix] = Array.Empty<QuizDefinition>();
            return;
        }

        try
        {
            using var reader = new StreamReader(stream);
            var json = reader.ReadToEnd();
            var data = JsonSerializer.Deserialize<QuizFileSchema>(json);

            if (data?.Quizzes == null)
            {
                this.log.Warning("Failed to deserialize quizzes for {Job}", jobPrefix);
                this.quizzesByJob[jobPrefix] = Array.Empty<QuizDefinition>();
                return;
            }

            var quizzes = new List<QuizDefinition>();
            foreach (var quizJson in data.Quizzes)
            {
                var questions = new List<QuizQuestion>();
                foreach (var qJson in quizJson.Questions)
                {
                    questions.Add(new QuizQuestion
                    {
                        QuestionId = qJson.QuestionId,
                        ConceptId = qJson.ConceptId,
                        Scenario = qJson.Scenario,
                        Question = qJson.Question,
                        Options = qJson.Options,
                        CorrectIndex = qJson.CorrectIndex,
                        Explanation = qJson.Explanation,
                    });
                }

                var quiz = new QuizDefinition
                {
                    QuizId = quizJson.QuizId,
                    LessonId = quizJson.LessonId,
                    Title = quizJson.Title,
                    PassingScore = quizJson.PassingScore,
                    Questions = questions.ToArray(),
                };

                quizzes.Add(quiz);
                this.quizzesById[quiz.QuizId] = quiz;
                this.quizzesByLessonId[quiz.LessonId] = quiz;
            }

            this.quizzesByJob[jobPrefix] = quizzes.ToArray();
        }
        catch (Exception ex)
        {
            this.log.Error(ex, "Error loading quizzes for {Job}", jobPrefix);
            this.quizzesByJob[jobPrefix] = Array.Empty<QuizDefinition>();
        }
    }

    public LessonDefinition? GetLesson(string lessonId)
    {
        return this.lessonsById.TryGetValue(lessonId, out var lesson) ? lesson : null;
    }

    public QuizDefinition? GetQuiz(string quizId)
    {
        return this.quizzesById.TryGetValue(quizId, out var quiz) ? quiz : null;
    }

    public QuizDefinition? GetQuizForLesson(string lessonId)
    {
        return this.quizzesByLessonId.TryGetValue(lessonId, out var quiz) ? quiz : null;
    }

    public IReadOnlyList<LessonDefinition> GetLessonsForJob(string jobPrefix)
    {
        var key = jobPrefix.ToLowerInvariant();
        return this.lessonsByJob.TryGetValue(key, out var lessons) ? lessons : Array.Empty<LessonDefinition>();
    }

    public IReadOnlyList<QuizDefinition> GetQuizzesForJob(string jobPrefix)
    {
        var key = jobPrefix.ToLowerInvariant();
        return this.quizzesByJob.TryGetValue(key, out var quizzes) ? quizzes : Array.Empty<QuizDefinition>();
    }

    public IReadOnlyList<string> GetAllJobPrefixes() => JobPrefixes;

    public IReadOnlyCollection<LessonDefinition> GetAllLessons() => this.lessonsById.Values;

    public IReadOnlyCollection<QuizDefinition> GetAllQuizzes() => this.quizzesById.Values;
}
