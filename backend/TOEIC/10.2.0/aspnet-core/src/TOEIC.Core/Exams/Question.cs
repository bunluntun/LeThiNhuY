using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Abp.Domain.Entities;

namespace TOEIC.Exams
{
    public class Question : Entity<int>
    {
        public const int MaxHintLength = 2000;

        public int ExamId { get; set; }
        public virtual Exam Exam { get; set; }

        public int? PassageGroupId { get; set; }
        public virtual PassageGroup PassageGroup { get; set; }

        /// <summary>
        /// 5, 6, or 7
        /// </summary>
        public int PartNumber { get; set; }

        /// <summary>
        /// Question number in TOEIC Reading (101..200)
        /// </summary>
        public int QuestionNumber { get; set; }

        [Required]
        public string Content { get; set; }

        [StringLength(MaxHintLength)]
        public string Hint { get; set; }

        public bool AllowShuffleQuestion { get; set; }

        public bool AllowShuffleAnswer { get; set; }

        public int OrderIndex { get; set; }

        public virtual ICollection<AnswerOption> Options { get; set; } = new List<AnswerOption>();
    }
}
