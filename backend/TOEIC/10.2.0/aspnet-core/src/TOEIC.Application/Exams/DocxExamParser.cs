using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

namespace TOEIC.Exams
{
    public class ParsedExamResult
    {
        public string Title { get; set; }
        public int DurationMinutes { get; set; } = 75;
        public List<ParsedPassage> Passages { get; set; } = new List<ParsedPassage>();
        public List<ParsedQuestion> Questions { get; set; } = new List<ParsedQuestion>();
        public List<string> Errors { get; set; } = new List<string>();
        public bool IsValid => Errors.Count == 0;
    }

    public class ParsedPassage
    {
        public int TempId { get; set; }
        public int PartNumber { get; set; }
        public string Title { get; set; }
        public string ContentHtml { get; set; }
        public int OrderIndex { get; set; }
    }

    public class ParsedQuestion
    {
        public int? PassageTempId { get; set; }
        public int PartNumber { get; set; }
        public int QuestionNumber { get; set; }
        public string Content { get; set; }
        public Dictionary<string, string> Options { get; set; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public string CorrectLabel { get; set; }
        public string Hint { get; set; }
        public bool AllowShuffleQuestion { get; set; }
        public bool AllowShuffleAnswer { get; set; }
        public int OrderIndex { get; set; }
    }

    /// <summary>
    /// Strict parser for TOEIC Reading .docx files using student ID prefix tags [2380602632_...]
    /// </summary>
    public static class DocxExamParser
    {
        public const string StudentPrefix = "2380602632";

        private static readonly Regex TagRegex = new Regex(
            $@"\[{StudentPrefix}_([A-Z_]+)\]\s*(.*)",
            RegexOptions.Compiled);

        private static readonly Regex PassageEndRegex = new Regex(
            $@"\[/{StudentPrefix}_PASSAGE\]",
            RegexOptions.Compiled);

        public static ParsedExamResult Parse(Stream docxStream, string fallbackTitle = "TOEIC Reading Test")
        {
            var result = new ParsedExamResult { Title = fallbackTitle };
            var lines = new List<string>();

            try
            {
                using var doc = WordprocessingDocument.Open(docxStream, false);
                var body = doc.MainDocumentPart?.Document?.Body;
                if (body == null)
                {
                    result.Errors.Add("File Word không có nội dung.");
                    return result;
                }

                foreach (var para in body.Elements<Paragraph>())
                {
                    var text = para.InnerText?.Trim();
                    if (!string.IsNullOrEmpty(text))
                    {
                        lines.Add(text);
                    }
                }
            }
            catch (Exception ex)
            {
                result.Errors.Add($"Không thể đọc file .docx: {ex.Message}");
                return result;
            }

            if (lines.Count == 0)
            {
                result.Errors.Add("File Word rỗng, không tìm thấy thẻ định dạng.");
                return result;
            }

            int currentPart = 0;
            bool inPassage = false;
            var passageBuilder = new StringBuilder();
            ParsedPassage currentPassage = null;
            ParsedQuestion currentQuestion = null;
            int passageCounter = 0;
            int questionOrder = 0;

            void FlushQuestion(int lineNo)
            {
                if (currentQuestion == null) return;
                ValidateQuestion(currentQuestion, result.Errors, lineNo);
                result.Questions.Add(currentQuestion);
                currentQuestion = null;
            }

            for (int i = 0; i < lines.Count; i++)
            {
                int lineNo = i + 1;
                string line = lines[i];

                if (PassageEndRegex.IsMatch(line))
                {
                    if (!inPassage || currentPassage == null)
                    {
                        result.Errors.Add($"Dòng {lineNo}: Thẻ đóng [/{StudentPrefix}_PASSAGE] không có thẻ mở tương ứng.");
                        continue;
                    }
                    currentPassage.ContentHtml = passageBuilder.ToString().Trim();
                    if (string.IsNullOrWhiteSpace(currentPassage.ContentHtml))
                    {
                        result.Errors.Add($"Dòng {lineNo}: Nội dung bài đọc [PASSAGE] không được để trống.");
                    }
                    result.Passages.Add(currentPassage);
                    passageBuilder.Clear();
                    inPassage = false;
                    continue;
                }

                var match = TagRegex.Match(line);
                if (!match.Success)
                {
                    if (inPassage)
                    {
                        passageBuilder.AppendLine(line);
                    }
                    continue;
                }

                string tag = match.Groups[1].Value;
                string value = match.Groups[2].Value.Trim();

                if (inPassage && tag != "PASSAGE")
                {
                    passageBuilder.AppendLine(line);
                    continue;
                }

                switch (tag)
                {
                    case "EXAM":
                        if (!string.IsNullOrWhiteSpace(value))
                            result.Title = value;
                        break;

                    case "DURATION":
                        if (int.TryParse(value, out int dur) && dur > 0)
                            result.DurationMinutes = dur;
                        else
                            result.Errors.Add($"Dòng {lineNo}: Giá trị [{StudentPrefix}_DURATION] không hợp lệ: '{value}'.");
                        break;

                    case "PART":
                        FlushQuestion(lineNo);
                        if (int.TryParse(value, out int part) && (part == 5 || part == 6 || part == 7))
                        {
                            currentPart = part;
                            if (part == 5) currentPassage = null;
                        }
                        else
                        {
                            result.Errors.Add($"Dòng {lineNo}: Giá trị [{StudentPrefix}_PART] phải là 5, 6 hoặc 7 (nhận được '{value}').");
                        }
                        break;

                    case "PASSAGE":
                        FlushQuestion(lineNo);
                        if (currentPart != 6 && currentPart != 7)
                        {
                            result.Errors.Add($"Dòng {lineNo}: Thẻ [{StudentPrefix}_PASSAGE] chỉ dùng cho Part 6 hoặc Part 7.");
                        }
                        inPassage = true;
                        passageCounter++;
                        passageBuilder.Clear();
                        currentPassage = new ParsedPassage
                        {
                            TempId = passageCounter,
                            PartNumber = currentPart,
                            Title = string.IsNullOrWhiteSpace(value) ? $"Passage {passageCounter}" : value,
                            OrderIndex = passageCounter
                        };
                        break;

                    case "Q":
                        FlushQuestion(lineNo);
                        if (currentPart == 0)
                        {
                            result.Errors.Add($"Dòng {lineNo}: Thiếu thẻ [{StudentPrefix}_PART] trước câu hỏi.");
                        }
                        if ((currentPart == 6 || currentPart == 7) && currentPassage == null)
                        {
                            result.Errors.Add($"Dòng {lineNo}: Câu hỏi thuộc Part {currentPart} nhưng thiếu bài đọc [{StudentPrefix}_PASSAGE].");
                        }

                        var qMatch = Regex.Match(value, @"^(\d+)\.?\s*(.*)$");
                        if (!qMatch.Success || !int.TryParse(qMatch.Groups[1].Value, out int qNum))
                        {
                            result.Errors.Add($"Dòng {lineNo}: Thẻ [{StudentPrefix}_Q] phải bắt đầu bằng số thứ tự câu (VD: 101. Nội dung...).");
                            continue;
                        }

                        questionOrder++;
                        currentQuestion = new ParsedQuestion
                        {
                            PassageTempId = (currentPart == 6 || currentPart == 7) ? currentPassage?.TempId : null,
                            PartNumber = currentPart,
                            QuestionNumber = qNum,
                            Content = string.IsNullOrWhiteSpace(qMatch.Groups[2].Value)
                                ? $"Question {qNum}"
                                : qMatch.Groups[2].Value.Trim(),
                            OrderIndex = questionOrder
                        };
                        break;

                    case "A":
                    case "B":
                    case "C":
                    case "D":
                        if (currentQuestion == null)
                        {
                            result.Errors.Add($"Dòng {lineNo}: Đáp án [{StudentPrefix}_{tag}] nằm ngoài câu hỏi [{StudentPrefix}_Q].");
                            continue;
                        }
                        if (string.IsNullOrWhiteSpace(value))
                        {
                            result.Errors.Add($"Câu {currentQuestion.QuestionNumber} (dòng {lineNo}): Đáp án {tag} không được để trống.");
                        }
                        currentQuestion.Options[tag] = value;
                        break;

                    case "ANS":
                        if (currentQuestion == null)
                        {
                            result.Errors.Add($"Dòng {lineNo}: Thẻ [{StudentPrefix}_ANS] nằm ngoài câu hỏi.");
                            continue;
                        }
                        var ans = value.ToUpperInvariant();
                        if (ans != "A" && ans != "B" && ans != "C" && ans != "D")
                        {
                            result.Errors.Add($"Câu {currentQuestion.QuestionNumber} (dòng {lineNo}): Đáp án đúng [{StudentPrefix}_ANS] phải là A, B, C hoặc D (nhận được '{value}').");
                        }
                        currentQuestion.CorrectLabel = ans;
                        break;

                    case "HINT":
                        if (currentQuestion != null)
                            currentQuestion.Hint = value;
                        break;

                    case "SHUFFLE_Q":
                        if (currentQuestion != null)
                            currentQuestion.AllowShuffleQuestion = ParseBool(value);
                        break;

                    case "SHUFFLE_A":
                        if (currentQuestion != null)
                            currentQuestion.AllowShuffleAnswer = ParseBool(value);
                        break;
                }
            }

            if (inPassage)
            {
                result.Errors.Add($"Thiếu thẻ đóng [/{StudentPrefix}_PASSAGE] ở cuối file.");
            }

            FlushQuestion(lines.Count);

            if (result.Questions.Count == 0)
            {
                result.Errors.Add("Không tìm thấy câu hỏi nào trong file Word.");
                return result;
            }

            // Check duplicate question numbers & sequential order
            var seenNumbers = new HashSet<int>();
            int prevNum = -1;
            foreach (var q in result.Questions)
            {
                if (!seenNumbers.Add(q.QuestionNumber))
                {
                    result.Errors.Add($"Trùng số thứ tự câu hỏi: {q.QuestionNumber}.");
                }
                if (prevNum != -1 && q.QuestionNumber != prevNum + 1)
                {
                    result.Errors.Add($"Sai thứ tự câu hỏi: câu {q.QuestionNumber} không nối tiếp sau câu {prevNum}.");
                }
                prevNum = q.QuestionNumber;
            }

            // Check duplicate question contents (ignore generic Part 6 "Question 131" placeholders)
            var seenContents = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var q in result.Questions)
            {
                if (q.PartNumber == 6 && Regex.IsMatch(q.Content, @"^Question\s+\d+$", RegexOptions.IgnoreCase))
                    continue;

                var normalized = Regex.Replace(q.Content.Trim(), @"\s+", " ");
                if (seenContents.TryGetValue(normalized, out int dupNum))
                {
                    result.Errors.Add($"Nội dung câu hỏi trùng lặp giữa câu {dupNum} và câu {q.QuestionNumber}: \"{normalized}\".");
                }
                else
                {
                    seenContents[normalized] = q.QuestionNumber;
                }
            }

            return result;
        }

        private static void ValidateQuestion(ParsedQuestion q, List<string> errors, int lineNo)
        {
            foreach (var opt in new[] { "A", "B", "C", "D" })
            {
                if (!q.Options.ContainsKey(opt))
                {
                    errors.Add($"Câu {q.QuestionNumber} (gần dòng {lineNo}): Thiếu đáp án [{StudentPrefix}_{opt}].");
                }
            }
            if (string.IsNullOrEmpty(q.CorrectLabel))
            {
                errors.Add($"Câu {q.QuestionNumber} (gần dòng {lineNo}): Thiếu thẻ đáp án đúng [{StudentPrefix}_ANS].");
            }
        }

        private static bool ParseBool(string value)
        {
            return value.Equals("true", StringComparison.OrdinalIgnoreCase)
                   || value.Equals("1", StringComparison.OrdinalIgnoreCase)
                   || value.Equals("yes", StringComparison.OrdinalIgnoreCase);
        }
    }
}
