using System.ComponentModel.DataAnnotations;
using Abp.Domain.Entities;

namespace TOEIC.Exams
{
    public class AnswerOption : Entity<int>
    {
        public const int MaxLabelLength = 10;

        public int QuestionId { get; set; }
        public virtual Question Question { get; set; }

        /// <summary>
        /// A, B, C, or D
        /// </summary>
        [Required]
        [StringLength(MaxLabelLength)]
        public string Label { get; set; }

        [Required]
        public string Content { get; set; }

        public bool IsCorrect { get; set; }
    }
}
