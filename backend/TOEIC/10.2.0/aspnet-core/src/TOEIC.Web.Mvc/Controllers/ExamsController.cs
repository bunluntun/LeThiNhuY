using System.Threading.Tasks;
using Abp.AspNetCore.Mvc.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using TOEIC.Authorization;
using TOEIC.Controllers;
using TOEIC.Exams;
using TOEIC.Exams.Dto;

namespace TOEIC.Web.Controllers
{
    [AbpMvcAuthorize(PermissionNames.Pages_Exams)]
    public class ExamsController : TOEICControllerBase
    {
        private readonly IExamAppService _examAppService;

        public ExamsController(IExamAppService examAppService)
        {
            _examAppService = examAppService;
        }

        public async Task<IActionResult> Index()
        {
            var exams = await _examAppService.GetAllExamsAsync();
            return View(exams);
        }

        [HttpGet]
        public IActionResult Upload()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Upload(IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                ViewBag.Errors = new[] { "Vui lòng chọn file Word (.docx) để tải lên." };
                return View();
            }

            if (!file.FileName.EndsWith(".docx", System.StringComparison.OrdinalIgnoreCase))
            {
                ViewBag.Errors = new[] { "Chỉ hỗ trợ định dạng file .docx." };
                return View();
            }

            using var stream = file.OpenReadStream();
            var result = await _examAppService.ImportFromDocxAsync(stream, file.FileName);

            if (!result.Success)
            {
                ViewBag.Errors = result.Errors;
                return View();
            }

            TempData["SuccessMessage"] = $"Import thành công đề thi \"{result.ExamTitle}\" ({result.ImportedQuestions} câu hỏi, {result.ImportedPassages} bài đọc).";
            return RedirectToAction("Preview", new { id = result.ExamId });
        }

        public async Task<IActionResult> Preview(int id)
        {
            var detail = await _examAppService.GetExamDetailAsync(id);
            return View(detail);
        }

        public async Task<IActionResult> Statistics(int id)
        {
            var stats = await _examAppService.GetExamStatisticsAsync(id);
            return View(stats);
        }

        [HttpPost]
        public async Task<IActionResult> TogglePublish(int id)
        {
            await _examAppService.TogglePublishAsync(id);
            return RedirectToAction("Index");
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            await _examAppService.DeleteExamAsync(id);
            return RedirectToAction("Index");
        }

        [HttpPost]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> UpdateQuestion([FromBody] UpdateQuestionInput input)
        {
            await _examAppService.UpdateQuestionAsync(input);
            return Json(new { success = true });
        }

        [HttpPost]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> UpdatePassage([FromBody] UpdatePassageInput input)
        {
            await _examAppService.UpdatePassageAsync(input);
            return Json(new { success = true });
        }
    }
}
