namespace Daedalus.Services.Training;

using System.Collections.Generic;
using Daedalus.Config;
using Daedalus.Services.Analytics;

public interface ITrainingService
{
    #region Skill Level Detection (v3.27.0)

    /// <summary><paramref name="jobPrefix"/> is e.g. "whm", "sch", "drg".</summary>
    SkillLevelResult GetSkillLevel(string jobPrefix);

    ExplanationVerbosity GetEffectiveVerbosity(ActionExplanation explanation, string jobPrefix);

    int GetConceptExposureCount(string conceptId);

    #endregion

    #region Concept Mastery (v3.28.0)

    /// <summary>Called from handlers when a concept opportunity occurs; <paramref name="reason"/> is for logging.</summary>
    void RecordConceptApplication(string conceptId, bool wasSuccessful, string? reason = null);

    ConceptMasteryResult GetConceptMastery(string jobPrefix);

    string[] GetStrugglingConcepts(string jobPrefix);

    string[] GetMasteredConcepts(string jobPrefix);

    #endregion

    #region Lesson Management

    IReadOnlyList<LessonDefinition> GetLessonsForJob(string jobPrefix);

    LessonDefinition? GetLesson(string lessonId);

    LearningPathRecommendation GetNextRecommendedLesson(string jobPrefix);

    bool IsLessonComplete(string lessonId);

    void MarkLessonComplete(string lessonId);

    bool AreLessonPrerequisitesMet(string lessonId);

    #endregion

    #region Lesson Recommendations

    /// <summary>Based on recent fight performance.</summary>
    IReadOnlyList<LessonRecommendation> GetRecommendations();

    void UpdateRecommendations(FightSession session);

    /// <summary>From concept mastery alone; false when there is no mastery data.</summary>
    bool UpdateRecommendationsFromMastery(string jobPrefix);

    void DismissRecommendation(string lessonId);

    void ClearDismissedRecommendations();

    #endregion

    #region Skill Quizzes

    QuizDefinition? GetQuiz(string quizId);

    IReadOnlyList<QuizDefinition> GetQuizzesForJob(string jobPrefix);

    QuizDefinition? GetQuizForLesson(string lessonId);

    bool IsQuizPassed(string quizId);

    QuizAttempt? GetBestAttempt(string quizId);

    void RecordQuizAttempt(QuizAttempt attempt);

    #endregion

    bool IsTrainingEnabled { get; set; }

    bool IsInCombat { get; }

    /// <summary>Most recent first, capped at the configured maximum.</summary>
    IReadOnlyList<ActionExplanation> RecentExplanations { get; }

    ActionExplanation? CurrentExplanation { get; }

    /// <summary>Called from handlers after an action executes.</summary>
    void RecordDecision(ActionExplanation explanation);

    LearningProgress GetProgress();

    void MarkConceptLearned(string conceptId);

    void UnmarkConceptLearned(string conceptId);

    /// <summary>Keeps learned concepts.</summary>
    void ClearExplanations();

    /// <summary>Called each frame.</summary>
    void Update();
}
