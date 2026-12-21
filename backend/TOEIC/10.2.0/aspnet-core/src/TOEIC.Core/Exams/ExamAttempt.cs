using System;
using System.Collections.Generic;
using Abp.Domain.Entities.Auditing;
using TOEIC.Authorization.Users;

namespace TOEIC.Exams
{
    public class ExamAttempt : FullAuditedEntity<int>
    {
        public int ExamId { get; set; }
        public virtual Exam Exam { get; set; }

        public long UserId { get; set; }
        public virtual User User { get; set; }

        public DateTime StartTime { get; set; }
        public DateTime? SubmitTime { get; set; }

        public int CorrectCount { get; set; }
        public int WrongCount { get; set; }
        public int SkippedCount { get; set; }

        /// <summary>
        /// Percentage or TOEIC Reading scaled score (e.g., 0..100 or 5..495)
        /// </summary>
        public double Score { get; set; }

        public bool IsSubmitted { get; set; }

        public virtual ICollection<UserAnswer> UserAnswers { get; set; } = new List<UserAnswer>();
    }
}
