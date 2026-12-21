class ExamCard {
  final int id;
  final String title;
  final String description;
  final int durationMinutes;
  final int totalQuestions;

  ExamCard({
    required this.id,
    required this.title,
    required this.description,
    required this.durationMinutes,
    required this.totalQuestions,
  });

  factory ExamCard.fromJson(Map<String, dynamic> json) => ExamCard(
        id: json['id'] ?? 0,
        title: json['title'] ?? '',
        description: json['description'] ?? '',
        durationMinutes: json['durationMinutes'] ?? 75,
        totalQuestions: json['totalQuestions'] ?? 0,
      );
}

class StudentOption {
  final int optionId;
  final String label;
  final String content;

  StudentOption({
    required this.optionId,
    required this.label,
    required this.content,
  });

  factory StudentOption.fromJson(Map<String, dynamic> json) => StudentOption(
        optionId: json['optionId'] ?? 0,
        label: json['label'] ?? '',
        content: json['content'] ?? '',
      );
}

class StudentQuestion {
  final int questionId;
  final int displayNumber;
  final int originalQuestionNumber;
  final int partNumber;
  final int? passageGroupId;
  final String? passageTitle;
  final String? passageContent;
  final String content;
  final List<StudentOption> options;

  StudentQuestion({
    required this.questionId,
    required this.displayNumber,
    required this.originalQuestionNumber,
    required this.partNumber,
    this.passageGroupId,
    this.passageTitle,
    this.passageContent,
    required this.content,
    required this.options,
  });

  factory StudentQuestion.fromJson(Map<String, dynamic> json) => StudentQuestion(
        questionId: json['questionId'] ?? 0,
        displayNumber: json['displayNumber'] ?? 0,
        originalQuestionNumber: json['originalQuestionNumber'] ?? 0,
        partNumber: json['partNumber'] ?? 5,
        passageGroupId: json['passageGroupId'],
        passageTitle: json['passageTitle'],
        passageContent: json['passageContent'],
        content: json['content'] ?? '',
        options: (json['options'] as List<dynamic>? ?? [])
            .map((e) => StudentOption.fromJson(e as Map<String, dynamic>))
            .toList(),
      );
}

class StartExamData {
  final int attemptId;
  final int examId;
  final String title;
  final int durationMinutes;
  final List<StudentQuestion> questions;

  StartExamData({
    required this.attemptId,
    required this.examId,
    required this.title,
    required this.durationMinutes,
    required this.questions,
  });

  factory StartExamData.fromJson(Map<String, dynamic> json) => StartExamData(
        attemptId: json['attemptId'] ?? 0,
        examId: json['examId'] ?? 0,
        title: json['title'] ?? '',
        durationMinutes: json['durationMinutes'] ?? 75,
        questions: (json['questions'] as List<dynamic>? ?? [])
            .map((e) => StudentQuestion.fromJson(e as Map<String, dynamic>))
            .toList(),
      );
}

class QuestionResultDetail {
  final int questionNumber;
  final int partNumber;
  final String content;
  final String? selectedLabel;
  final String? correctLabel;
  final bool isCorrect;
  final bool isSkipped;
  final String? hint;

  QuestionResultDetail({
    required this.questionNumber,
    required this.partNumber,
    required this.content,
    this.selectedLabel,
    this.correctLabel,
    required this.isCorrect,
    required this.isSkipped,
    this.hint,
  });

  factory QuestionResultDetail.fromJson(Map<String, dynamic> json) =>
      QuestionResultDetail(
        questionNumber: json['questionNumber'] ?? 0,
        partNumber: json['partNumber'] ?? 5,
        content: json['content'] ?? '',
        selectedLabel: json['selectedLabel'],
        correctLabel: json['correctLabel'],
        isCorrect: json['isCorrect'] ?? false,
        isSkipped: json['isSkipped'] ?? false,
        hint: json['hint'],
      );
}

class ExamResult {
  final int attemptId;
  final String examTitle;
  final int totalQuestions;
  final int correctCount;
  final int wrongCount;
  final int skippedCount;
  final double score;
  final List<QuestionResultDetail> details;

  ExamResult({
    required this.attemptId,
    required this.examTitle,
    required this.totalQuestions,
    required this.correctCount,
    required this.wrongCount,
    required this.skippedCount,
    required this.score,
    required this.details,
  });

  factory ExamResult.fromJson(Map<String, dynamic> json) => ExamResult(
        attemptId: json['attemptId'] ?? 0,
        examTitle: json['examTitle'] ?? '',
        totalQuestions: json['totalQuestions'] ?? 0,
        correctCount: json['correctCount'] ?? 0,
        wrongCount: json['wrongCount'] ?? 0,
        skippedCount: json['skippedCount'] ?? 0,
        score: (json['score'] ?? 0).toDouble(),
        details: (json['details'] as List<dynamic>? ?? [])
            .map((e) => QuestionResultDetail.fromJson(e as Map<String, dynamic>))
            .toList(),
      );
}
