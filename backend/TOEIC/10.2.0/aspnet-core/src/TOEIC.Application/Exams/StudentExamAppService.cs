using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Abp.Authorization;
using Abp.Domain.Repositories;
using Abp.Runtime.Session;
using Abp.UI;
using Microsoft.EntityFrameworkCore;
using TOEIC.Exams.Dto;

namespace TOEIC.Exams
{
    [AbpAuthorize]
    public class StudentExamAppService : TOEICAppServiceBase, IStudentExamAppService
    {
        private readonly IRepository<Exam, int> _examRepo;
        private readonly IRepository<Question, int> _questionRepo;
        private readonly IRepository<ExamAttempt, int> _attemptRepo;
        private readonly IRepository<UserAnswer, int> _userAnswerRepo;

        public StudentExamAppService(
            IRepository<Exam, int> examRepo,
            IRepository<Question, int> questionRepo,
            IRepository<ExamAttempt, int> attemptRepo,
            IRepository<UserAnswer, int> userAnswerRepo)
        {
            _examRepo = examRepo;
            _questionRepo = questionRepo;
            _attemptRepo = attemptRepo;
            _userAnswerRepo = userAnswerRepo;
        }

        public async Task<List<StudentExamCardDto>> GetPublishedExamsAsync()
        {
            return await _examRepo.GetAll()
                .Where(e => e.IsPublished)
                .OrderByDescending(e => e.CreationTime)
                .Select(e => new StudentExamCardDto
                {
                    Id = e.Id,
                    Title = e.Title,
                    Description = e.Description,
                    DurationMinutes = e.DurationMinutes,
                    TotalQuestions = e.TotalQuestions
                })
                .ToListAsync();
        }

        public async Task<StartExamOutputDto> StartExamAsync(int examId)
        {
            var exam = await _examRepo.GetAll()
                .Include(e => e.Questions)
                    .ThenInclude(q => q.Options)
                .Include(e => e.Questions)
                    .ThenInclude(q => q.PassageGroup)
                .AsSplitQuery()
                .FirstOrDefaultAsync(e => e.Id == examId && e.IsPublished);

            if (exam == null)
                throw new UserFriendlyException("Đề thi không tồn tại hoặc chưa được xuất bản.");

            var userId = AbpSession.GetUserId();
            var attempt = new ExamAttempt
            {
                ExamId = exam.Id,
                UserId = userId,
                StartTime = DateTime.Now,
                IsSubmitted = false
            };

            var attemptId = await _attemptRepo.InsertAndGetIdAsync(attempt);
            var rng = new Random();

            // Group Part 6 & 7 questions by passage so passages stay intact.
            // Part 5 questions with AllowShuffleQuestion can be shuffled.
            var part5 = exam.Questions.Where(q => q.PartNumber == 5).OrderBy(q => q.QuestionNumber).ToList();
            if (part5.Any(q => q.AllowShuffleQuestion))
            {
                var shuffleable = part5.Where(q => q.AllowShuffleQuestion).OrderBy(_ => rng.Next()).ToList();
                int idx = 0;
                for (int i = 0; i < part5.Count; i++)
                {
                    if (part5[i].AllowShuffleQuestion)
                        part5[i] = shuffleable[idx++];
                }
            }

            var part67 = exam.Questions
                .Where(q => q.PartNumber != 5)
                .OrderBy(q => q.PassageGroup?.OrderIndex ?? 999)
                .ThenBy(q => q.QuestionNumber)
                .ToList();

            var orderedQuestions = part5.Concat(part67).ToList();
            var resultQuestions = new List<StudentQuestionItemDto>();
            int displayNum = 1;

            foreach (var q in orderedQuestions)
            {
                var options = q.Options.OrderBy(o => o.Label).ToList();
                if (q.AllowShuffleAnswer)
                {
                    options = options.OrderBy(_ => rng.Next()).ToList();
                }

                var labels = new[] { "A", "B", "C", "D" };
                var optDtos = new List<StudentOptionDto>();
                for (int i = 0; i < options.Count; i++)
                {
                    optDtos.Add(new StudentOptionDto
                    {
                        OptionId = options[i].Id,
                        Label = i < labels.Length ? labels[i] : options[i].Label,
                        Content = options[i].Content
                    });
                }

                resultQuestions.Add(new StudentQuestionItemDto
                {
                    QuestionId = q.Id,
                    DisplayNumber = displayNum++,
                    OriginalQuestionNumber = q.QuestionNumber,
                    PartNumber = q.PartNumber,
                    PassageGroupId = q.PassageGroupId,
                    PassageTitle = q.PassageGroup?.Title,
                    PassageContent = q.PassageGroup?.ContentHtml,
                    Content = q.Content,
                    Options = optDtos
                });
            }

            return new StartExamOutputDto
            {
                AttemptId = attemptId,
                ExamId = exam.Id,
                Title = exam.Title,
                DurationMinutes = exam.DurationMinutes,
                StartTime = attempt.StartTime,
                Questions = resultQuestions
            };
        }

        public async Task<ExamResultDto> SubmitExamAsync(SubmitExamInputDto input)
        {
            var attempt = await _attemptRepo.GetAll()
                .Include(a => a.Exam)
                .FirstOrDefaultAsync(a => a.Id == input.AttemptId);

            if (attempt == null)
                throw new UserFriendlyException("Không tìm thấy lượt thi.");

            if (attempt.IsSubmitted)
                return await GetAttemptResultAsync(attempt.Id);

            var questions = await _questionRepo.GetAll()
                .Include(q => q.Options)
                .Where(q => q.ExamId == attempt.ExamId)
                .OrderBy(q => q.QuestionNumber)
                .ToListAsync();

            var answerMap = input.Answers
                .GroupBy(a => a.QuestionId)
                .ToDictionary(g => g.Key, g => g.Last().SelectedOptionId);

            int correct = 0, wrong = 0, skipped = 0;
            var details = new List<QuestionResultDetailDto>();

            foreach (var q in questions)
            {
                answerMap.TryGetValue(q.Id, out int? selectedOptionId);
                var correctOpt = q.Options.FirstOrDefault(o => o.IsCorrect);
                var selectedOpt = selectedOptionId.HasValue
                    ? q.Options.FirstOrDefault(o => o.Id == selectedOptionId.Value)
                    : null;

                bool isSkipped = selectedOpt == null;
                bool isCorrect = !isSkipped && correctOpt != null && selectedOpt.Id == correctOpt.Id;

                if (isSkipped) skipped++;
                else if (isCorrect) correct++;
                else wrong++;

                await _userAnswerRepo.InsertAsync(new UserAnswer
                {
                    ExamAttemptId = attempt.Id,
                    QuestionId = q.Id,
                    SelectedOptionId = selectedOpt?.Id,
                    IsCorrect = isCorrect
                });

                details.Add(new QuestionResultDetailDto
                {
                    QuestionId = q.Id,
                    QuestionNumber = q.QuestionNumber,
                    PartNumber = q.PartNumber,
                    Content = q.Content,
                    SelectedLabel = selectedOpt?.Label,
                    CorrectLabel = correctOpt?.Label,
                    IsCorrect = isCorrect,
                    IsSkipped = isSkipped,
                    Hint = q.Hint
                });
            }

            attempt.SubmitTime = DateTime.Now;
            attempt.CorrectCount = correct;
            attempt.WrongCount = wrong;
            attempt.SkippedCount = skipped;
            attempt.Score = questions.Count > 0 ? Math.Round((double)correct / questions.Count * 495, 0) : 0;
            attempt.IsSubmitted = true;

            await CurrentUnitOfWork.SaveChangesAsync();

            return new ExamResultDto
            {
                AttemptId = attempt.Id,
                ExamId = attempt.ExamId,
                ExamTitle = attempt.Exam.Title,
                TotalQuestions = questions.Count,
                CorrectCount = correct,
                WrongCount = wrong,
                SkippedCount = skipped,
                Score = attempt.Score,
                StartTime = attempt.StartTime,
                SubmitTime = attempt.SubmitTime.Value,
                Details = details
            };
        }

        public async Task<ExamResultDto> GetAttemptResultAsync(int attemptId)
        {
            var attempt = await _attemptRepo.GetAll()
                .Include(a => a.Exam)
                .Include(a => a.UserAnswers)
                    .ThenInclude(ua => ua.Question)
                        .ThenInclude(q => q.Options)
                .Include(a => a.UserAnswers)
                    .ThenInclude(ua => ua.SelectedOption)
                .FirstOrDefaultAsync(a => a.Id == attemptId);

            if (attempt == null)
                throw new UserFriendlyException("Không tìm thấy kết quả bài thi.");

            var details = attempt.UserAnswers
                .OrderBy(ua => ua.Question.QuestionNumber)
                .Select(ua => new QuestionResultDetailDto
                {
                    QuestionId = ua.QuestionId,
                    QuestionNumber = ua.Question.QuestionNumber,
                    PartNumber = ua.Question.PartNumber,
                    Content = ua.Question.Content,
                    SelectedLabel = ua.SelectedOption?.Label,
                    CorrectLabel = ua.Question.Options.FirstOrDefault(o => o.IsCorrect)?.Label,
                    IsCorrect = ua.IsCorrect,
                    IsSkipped = ua.SelectedOptionId == null,
                    Hint = ua.Question.Hint
                }).ToList();

            return new ExamResultDto
            {
                AttemptId = attempt.Id,
                ExamId = attempt.ExamId,
                ExamTitle = attempt.Exam.Title,
                TotalQuestions = attempt.Exam.TotalQuestions,
                CorrectCount = attempt.CorrectCount,
                WrongCount = attempt.WrongCount,
                SkippedCount = attempt.SkippedCount,
                Score = attempt.Score,
                StartTime = attempt.StartTime,
                SubmitTime = attempt.SubmitTime ?? attempt.StartTime,
                Details = details
            };
        }
    }
}
