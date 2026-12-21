using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Abp.Domain.Entities;

namespace TOEIC.Exams
{
    public class PassageGroup : Entity<int>
    {
        public const int MaxTitleLength = 256;
        public const int MaxImageUrlLength = 512;

        public int ExamId { get; set; }
        public virtual Exam Exam { get; set; }

        /// <summary>
        /// 6 or 7
        /// </summary>
        public int PartNumber { get; set; }

        [StringLength(MaxTitleLength)]
        public string Title { get; set; }

        [Required]
        public string ContentHtml { get; set; }

        [StringLength(MaxImageUrlLength)]
        public string ImageUrl { get; set; }

        public int OrderIndex { get; set; }

        public virtual ICollection<Question> Questions { get; set; } = new List<Question>();
    }
}
