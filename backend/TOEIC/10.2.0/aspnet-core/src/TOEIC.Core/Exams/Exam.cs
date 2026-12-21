using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Abp.Domain.Entities.Auditing;

namespace TOEIC.Exams
{
    public class Exam : FullAuditedEntity<int>
    {
        public const int MaxTitleLength = 256;
        public const int MaxDescriptionLength = 2000;

        [Required]
        [StringLength(MaxTitleLength)]
        public string Title { get; set; }

        [StringLength(MaxDescriptionLength)]
        public string Description { get; set; }

        public int DurationMinutes { get; set; } = 75;

        public int TotalQuestions { get; set; }

        public bool IsPublished { get; set; }

        public bool AllowShuffleQuestions { get; set; } = true;

        public bool AllowShuffleAnswers { get; set; } = true;

        public virtual ICollection<PassageGroup> PassageGroups { get; set; } = new List<PassageGroup>();
        public virtual ICollection<Question> Questions { get; set; } = new List<Question>();
        public virtual ICollection<ExamAttempt> Attempts { get; set; } = new List<ExamAttempt>();
    }
}
