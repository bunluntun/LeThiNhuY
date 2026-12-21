using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Abp.Application.Services;
using TOEIC.Exams.Dto;

namespace TOEIC.Exams
{
    public interface IExamAppService : IApplicationService
    {
        Task<List<ExamListDto>> GetAllExamsAsync();
        Task<ExamUploadResultDto> ImportFromDocxAsync(Stream docxStream, string fileName);
        Task<ExamDetailDto> GetExamDetailAsync(int examId);
        Task UpdateQuestionAsync(UpdateQuestionInput input);
        Task UpdatePassageAsync(UpdatePassageInput input);
        Task TogglePublishAsync(int examId);
        Task DeleteExamAsync(int examId);
        Task<ExamStatisticsDto> GetExamStatisticsAsync(int examId);
    }
}
