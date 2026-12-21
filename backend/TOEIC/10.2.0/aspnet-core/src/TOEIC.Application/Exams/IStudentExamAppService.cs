using System.Collections.Generic;
using System.Threading.Tasks;
using Abp.Application.Services;
using TOEIC.Exams.Dto;

namespace TOEIC.Exams
{
    public interface IStudentExamAppService : IApplicationService
    {
        Task<List<StudentExamCardDto>> GetPublishedExamsAsync();
        Task<StartExamOutputDto> StartExamAsync(int examId);
        Task<ExamResultDto> SubmitExamAsync(SubmitExamInputDto input);
        Task<ExamResultDto> GetAttemptResultAsync(int attemptId);
    }
}
