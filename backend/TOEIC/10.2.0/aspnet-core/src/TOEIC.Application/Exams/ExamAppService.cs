using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Abp.Authorization;
using Abp.Domain.Repositories;
using Abp.UI;
using Microsoft.EntityFrameworkCore;
using TOEIC.Authorization;
using TOEIC.Exams.Dto;

namespace TOEIC.Exams
{
    [AbpAuthorize(PermissionNames.Pages_Exams)]
    public class ExamAppService : TOEICAppServiceBase, IExamAppService
    {
        private readonly IRepository<Exam, int> _examRepo;
        private readonly IRepository<PassageGroup, int> _passageRepo;
        private readonly IRepository<Question, int> _questionRepo;
        private readonly IRepository<AnswerOption, int> _optionRepo;
        private readonly IRepository<ExamAttempt, int> _attemptRepo;
        private readonly IRepository<UserAnswer, int> _userAnswerRepo;

        public ExamAppService(
            IRepository<Exam, int> examRepo,
            IRepository<PassageGroup, int> passageRepo,
            IRepository<Question, int> questionRepo,
            IRepository<AnswerOption, int> optionRepo,
            IRepository<ExamAttempt, int> attemptRepo,
            IRepository<UserAnswer, int> userAnswerRepo)
        {
            _examRepo = examRepo;
            _passageRepo = passageRepo;
            _questionRepo = questionRepo;
            _optionRepo = optionRepo;
            _attemptRepo = attemptRepo;
            _userAnswerRepo = userAnswerRepo;
        }

        public async Task<List<ExamListDto>> GetAllExamsAsync()
        {
            var exams = await _examRepo.GetAll()
                .OrderByDescending(e => e.CreationTime)
                .Select(e => new ExamListDto
                {
                    Id = e.Id,
                    Title = e.Title,
                    Description = e.Description,
                    DurationMinutes = e.DurationMinutes,
                    TotalQuestions = e.TotalQuestions,
                    IsPublished = e.IsPublished,
                    AllowShuffleQuestions = e.AllowShuffleQuestions,
                    AllowShuffleAnswers = e.AllowShuffleAnswers,
                    AttemptCount = e.Attempts.Count(a => a.IsSubmitted),
                    CreationTime = e.CreationTime
                })
                .ToListAsync();

            return exams;
        }

        public async Task<ExamUploadResultDto> ImportFromDocxAsync(Stream docxStream, string fileName)
        {
            var fallbackTitle = Path.GetFileNameWithoutExtension(fileName) ?? "TOEIC Reading Test";
            var parsed = DocxExamParser.Parse(docxStream, fallbackTitle);

            if (!parsed.IsValid)
            {
                // Strict rollback policy: do NOT save anything to database
                return new ExamUploadResultDto
                {
                    Success = false,
                    Errors = parsed.Errors
                };
            }

            var exam = new Exam
            {
                Title = parsed.Title,
                Description = $"Imported from {fileName}",
                DurationMinutes = parsed.DurationMinutes,
                TotalQuestions = parsed.Questions.Count,
                IsPublished = false,
                AllowShuffleQuestions = parsed.Questions.Any(q => q.AllowShuffleQuestion),
                AllowShuffleAnswers = parsed.Questions.Any(q => q.AllowShuffleAnswer)
            };

            var examId = await _examRepo.InsertAndGetIdAsync(exam);

            var passageIdMap = new Dictionary<int, int>();
            foreach (var p in parsed.Passages)
            {
                var entity = new PassageGroup
                {
                    ExamId = examId,
                    PartNumber = p.PartNumber,
                    Title = p.Title,
                    ContentHtml = p.ContentHtml,
                    OrderIndex = p.OrderIndex
                };
                var newId = await _passageRepo.InsertAndGetIdAsync(entity);
                passageIdMap[p.TempId] = newId;
            }

            foreach (var q in parsed.Questions)
            {
                int? passageId = null;
                if (q.PassageTempId.HasValue && passageIdMap.TryGetValue(q.PassageTempId.Value, out int mappedId))
                {
                    passageId = mappedId;
                }

                var qEntity = new Question
                {
                    ExamId = examId,
                    PassageGroupId = passageId,
                    PartNumber = q.PartNumber,
                    QuestionNumber = q.QuestionNumber,
                    Content = q.Content,
                    Hint = q.Hint,
                    AllowShuffleQuestion = q.AllowShuffleQuestion,
                    AllowShuffleAnswer = q.AllowShuffleAnswer,
                    OrderIndex = q.OrderIndex
                };
                var qId = await _questionRepo.InsertAndGetIdAsync(qEntity);

                foreach (var label in new[] { "A", "B", "C", "D" })
                {
                    await _optionRepo.InsertAsync(new AnswerOption
                    {
                        QuestionId = qId,
                        Label = label,
                        Content = q.Options[label],
                        IsCorrect = string.Equals(label, q.CorrectLabel, StringComparison.OrdinalIgnoreCase)
                    });
                }
            }

            await CurrentUnitOfWork.SaveChangesAsync();

            return new ExamUploadResultDto
            {
                Success = true,
                ExamId = examId,
                ExamTitle = exam.Title,
                ImportedQuestions = parsed.Questions.Count,
                ImportedPassages = parsed.Passages.Count
            };
        }

        public async Task<ExamDetailDto> GetExamDetailAsync(int examId)
        {
            var exam = await _examRepo.GetAll()
                .Include(e => e.PassageGroups)
                    .ThenInclude(p => p.Questions)
                        .ThenInclude(q => q.Options)
                .Include(e => e.Questions)
                    .ThenInclude(q => q.Options)
                .AsSplitQuery()
                .FirstOrDefaultAsync(e => e.Id == examId);

            if (exam == null)
                throw new UserFriendlyException("Không tìm thấy đề thi.");

            return new ExamDetailDto
            {
                Id = exam.Id,
                Title = exam.Title,
                Description = exam.Description,
                DurationMinutes = exam.DurationMinutes,
                TotalQuestions = exam.TotalQuestions,
                IsPublished = exam.IsPublished,
                AllowShuffleQuestions = exam.AllowShuffleQuestions,
                AllowShuffleAnswers = exam.AllowShuffleAnswers,
                StandaloneQuestions = exam.Questions
                    .Where(q => q.PassageGroupId == null)
                    .OrderBy(q => q.QuestionNumber)
                    .Select(MapQuestion)
                    .ToList(),
                Passages = exam.PassageGroups
                    .OrderBy(p => p.OrderIndex)
                    .Select(p => new PassageGroupDto
                    {
                        Id = p.Id,
                        PartNumber = p.PartNumber,
                        Title = p.Title,
                        ContentHtml = p.ContentHtml,
                        ImageUrl = p.ImageUrl,
                        OrderIndex = p.OrderIndex,
                        Questions = p.Questions
                            .OrderBy(q => q.QuestionNumber)
                            .Select(MapQuestion)
                            .ToList()
                    }).ToList()
            };
        }

        public async Task UpdateQuestionAsync(UpdateQuestionInput input)
        {
            var q = await _questionRepo.GetAll()
                .Include(x => x.Options)
                .FirstOrDefaultAsync(x => x.Id == input.Id);

            if (q == null)
                throw new UserFriendlyException("Không tìm thấy câu hỏi.");

            q.Content = input.Content;
            q.Hint = input.Hint;
            q.AllowShuffleQuestion = input.AllowShuffleQuestion;
            q.AllowShuffleAnswer = input.AllowShuffleAnswer;

            foreach (var optInput in input.Options)
            {
                var opt = q.Options.FirstOrDefault(o => o.Id == optInput.Id);
                if (opt != null)
                {
                    opt.Content = optInput.Content;
                    opt.IsCorrect = optInput.IsCorrect;
                }
            }

            await CurrentUnitOfWork.SaveChangesAsync();
        }

        public async Task UpdatePassageAsync(UpdatePassageInput input)
        {
            var p = await _passageRepo.GetAsync(input.Id);
            p.Title = input.Title;
            p.ContentHtml = input.ContentHtml;
            await CurrentUnitOfWork.SaveChangesAsync();
        }

        public async Task TogglePublishAsync(int examId)
        {
            var exam = await _examRepo.GetAsync(examId);
            exam.IsPublished = !exam.IsPublished;
            await CurrentUnitOfWork.SaveChangesAsync();
        }

        public async Task DeleteExamAsync(int examId)
        {
            await _examRepo.DeleteAsync(examId);
        }

        public async Task<ExamStatisticsDto> GetExamStatisticsAsync(int examId)
        {
            var exam = await _examRepo.GetAsync(examId);
            var attempts = await _attemptRepo.GetAll()
                .Where(a => a.ExamId == examId && a.IsSubmitted)
                .ToListAsync();

            var dto = new ExamStatisticsDto
            {
                ExamId = exam.Id,
                ExamTitle = exam.Title,
                TotalAttempts = attempts.Count,
                AverageScore = attempts.Count > 0 ? Math.Round(attempts.Average(a => a.Score), 2) : 0,
                HighestScore = attempts.Count > 0 ? Math.Round(attempts.Max(a => a.Score), 2) : 0,
                LowestScore = attempts.Count > 0 ? Math.Round(attempts.Min(a => a.Score), 2) : 0
            };

            if (attempts.Count > 0)
            {
                var attemptIds = attempts.Select(a => a.Id).ToList();
                var topMissed = await _userAnswerRepo.GetAll()
                    .Include(ua => ua.Question)
                    .Where(ua => attemptIds.Contains(ua.ExamAttemptId))
                    .GroupBy(ua => new
                    {
                        ua.QuestionId,
                        ua.Question.QuestionNumber,
                        ua.Question.PartNumber,
                        ua.Question.Content
                    })
                    .Select(g => new MostMissedQuestionDto
                    {
                        QuestionId = g.Key.QuestionId,
                        QuestionNumber = g.Key.QuestionNumber,
                        PartNumber = g.Key.PartNumber,
                        Content = g.Key.Content,
                        TotalAnswered = g.Count(),
                        WrongCount = g.Count(x => !x.IsCorrect)
                    })
                    .Where(x => x.WrongCount > 0)
                    .OrderByDescending(x => x.WrongCount)
                    .Take(10)
                    .ToListAsync();

                foreach (var item in topMissed)
                {
                    item.WrongRate = item.TotalAnswered > 0
                        ? Math.Round((double)item.WrongCount / item.TotalAnswered * 100, 1)
                        : 0;
                }

                dto.TopMissedQuestions = topMissed;
            }

            return dto;
        }

        private static QuestionDto MapQuestion(Question q)
        {
            return new QuestionDto
            {
                Id = q.Id,
                PassageGroupId = q.PassageGroupId,
                PartNumber = q.PartNumber,
                QuestionNumber = q.QuestionNumber,
                Content = q.Content,
                Hint = q.Hint,
                AllowShuffleQuestion = q.AllowShuffleQuestion,
                AllowShuffleAnswer = q.AllowShuffleAnswer,
                OrderIndex = q.OrderIndex,
                Options = q.Options
                    .OrderBy(o => o.Label)
                    .Select(o => new AnswerOptionDto
                    {
                        Id = o.Id,
                        Label = o.Label,
                        Content = o.Content,
                        IsCorrect = o.IsCorrect
                    }).ToList()
            };
        }
    }
}
