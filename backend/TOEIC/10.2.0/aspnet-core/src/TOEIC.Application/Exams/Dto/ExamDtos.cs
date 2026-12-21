using System;
using System.Collections.Generic;

namespace TOEIC.Exams.Dto
{
    public class ExamListDto
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public int DurationMinutes { get; set; }
        public int TotalQuestions { get; set; }
        public bool IsPublished { get; set; }
        public bool AllowShuffleQuestions { get; set; }
        public bool AllowShuffleAnswers { get; set; }
        public int AttemptCount { get; set; }
        public DateTime CreationTime { get; set; }
    }

    public class ExamUploadResultDto
    {
        public bool Success { get; set; }
        public int? ExamId { get; set; }
        public string ExamTitle { get; set; }
        public int ImportedQuestions { get; set; }
        public int ImportedPassages { get; set; }
        public List<string> Errors { get; set; } = new List<string>();
    }

    public class ExamDetailDto
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public int DurationMinutes { get; set; }
        public int TotalQuestions { get; set; }
        public bool IsPublished { get; set; }
        public bool AllowShuffleQuestions { get; set; }
        public bool AllowShuffleAnswers { get; set; }
        public List<PassageGroupDto> Passages { get; set; } = new List<PassageGroupDto>();
        public List<QuestionDto> StandaloneQuestions { get; set; } = new List<QuestionDto>();
    }

    public class PassageGroupDto
    {
        public int Id { get; set; }
        public int PartNumber { get; set; }
        public string Title { get; set; }
        public string ContentHtml { get; set; }
        public string ImageUrl { get; set; }
        public int OrderIndex { get; set; }
        public List<QuestionDto> Questions { get; set; } = new List<QuestionDto>();
    }

    public class QuestionDto
    {
        public int Id { get; set; }
        public int? PassageGroupId { get; set; }
        public int PartNumber { get; set; }
        public int QuestionNumber { get; set; }
        public string Content { get; set; }
        public string Hint { get; set; }
        public bool AllowShuffleQuestion { get; set; }
        public bool AllowShuffleAnswer { get; set; }
        public int OrderIndex { get; set; }
        public List<AnswerOptionDto> Options { get; set; } = new List<AnswerOptionDto>();
    }

    public class AnswerOptionDto
    {
        public int Id { get; set; }
        public string Label { get; set; }
        public string Content { get; set; }
        public bool IsCorrect { get; set; }
    }

    public class UpdateQuestionInput
    {
        public int Id { get; set; }
        public string Content { get; set; }
        public string Hint { get; set; }
        public bool AllowShuffleQuestion { get; set; }
        public bool AllowShuffleAnswer { get; set; }
        public List<UpdateAnswerOptionInput> Options { get; set; } = new List<UpdateAnswerOptionInput>();
    }

    public class UpdateAnswerOptionInput
    {
        public int Id { get; set; }
        public string Label { get; set; }
        public string Content { get; set; }
        public bool IsCorrect { get; set; }
    }

    public class UpdatePassageInput
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public string ContentHtml { get; set; }
    }

    public class ExamStatisticsDto
    {
        public int ExamId { get; set; }
        public string ExamTitle { get; set; }
        public int TotalAttempts { get; set; }
        public double AverageScore { get; set; }
        public double HighestScore { get; set; }
        public double LowestScore { get; set; }
        public List<MostMissedQuestionDto> TopMissedQuestions { get; set; } = new List<MostMissedQuestionDto>();
    }

    public class MostMissedQuestionDto
    {
        public int QuestionId { get; set; }
        public int QuestionNumber { get; set; }
        public int PartNumber { get; set; }
        public string Content { get; set; }
        public int WrongCount { get; set; }
        public int TotalAnswered { get; set; }
        public double WrongRate { get; set; }
    }

    // Student Mobile DTOs
    public class StudentExamCardDto
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public int DurationMinutes { get; set; }
        public int TotalQuestions { get; set; }
    }

    public class StartExamOutputDto
    {
        public int AttemptId { get; set; }
        public int ExamId { get; set; }
        public string Title { get; set; }
        public int DurationMinutes { get; set; }
        public DateTime StartTime { get; set; }
        public List<StudentQuestionItemDto> Questions { get; set; } = new List<StudentQuestionItemDto>();
    }

    public class StudentQuestionItemDto
    {
        public int QuestionId { get; set; }
        public int DisplayNumber { get; set; }
        public int OriginalQuestionNumber { get; set; }
        public int PartNumber { get; set; }
        public int? PassageGroupId { get; set; }
        public string PassageTitle { get; set; }
        public string PassageContent { get; set; }
        public string Content { get; set; }
        public List<StudentOptionDto> Options { get; set; } = new List<StudentOptionDto>();
    }

    public class StudentOptionDto
    {
        public int OptionId { get; set; }
        public string Label { get; set; }
        public string Content { get; set; }
    }

    public class SubmitExamInputDto
    {
        public int AttemptId { get; set; }
        public List<SubmittedAnswerDto> Answers { get; set; } = new List<SubmittedAnswerDto>();
    }

    public class SubmittedAnswerDto
    {
        public int QuestionId { get; set; }
        public int? SelectedOptionId { get; set; }
    }

    public class ExamResultDto
    {
        public int AttemptId { get; set; }
        public int ExamId { get; set; }
        public string ExamTitle { get; set; }
        public int TotalQuestions { get; set; }
        public int CorrectCount { get; set; }
        public int WrongCount { get; set; }
        public int SkippedCount { get; set; }
        public double Score { get; set; }
        public DateTime StartTime { get; set; }
        public DateTime SubmitTime { get; set; }
        public List<QuestionResultDetailDto> Details { get; set; } = new List<QuestionResultDetailDto>();
    }

    public class QuestionResultDetailDto
    {
        public int QuestionId { get; set; }
        public int QuestionNumber { get; set; }
        public int PartNumber { get; set; }
        public string Content { get; set; }
        public string SelectedLabel { get; set; }
        public string CorrectLabel { get; set; }
        public bool IsCorrect { get; set; }
        public bool IsSkipped { get; set; }
        public string Hint { get; set; }
    }
}
