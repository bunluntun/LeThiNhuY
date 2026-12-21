import 'dart:async';
import 'package:flutter/material.dart';
import '../models/exam_models.dart';
import '../services/api_service.dart';
import 'result_screen.dart';

class ExamTakingScreen extends StatefulWidget {
  final StartExamData examData;
  const ExamTakingScreen({super.key, required this.examData});

  @override
  State<ExamTakingScreen> createState() => _ExamTakingScreenState();
}

class _ExamTakingScreenState extends State<ExamTakingScreen> {
  final _api = ApiService();
  late int _remainingSeconds;
  Timer? _timer;
  int _currentIndex = 0;
  bool _isLocked = false;
  bool _warned5Min = false;
  bool _submitting = false;

  // Map<questionId, selectedOptionId>
  final Map<int, int?> _answers = {};

  @override
  void initState() {
    super.initState();
    _remainingSeconds = widget.examData.durationMinutes * 60;
    _timer = Timer.periodic(const Duration(seconds: 1), (t) {
      if (!mounted) return;
      if (_remainingSeconds <= 1) {
        t.cancel();
        setState(() {
          _remainingSeconds = 0;
          _isLocked = true;
        });
        _submitExam(autoSubmitted: true);
      } else {
        setState(() => _remainingSeconds--);
        if (!_warned5Min && _remainingSeconds <= 300) {
          _warned5Min = true;
          ScaffoldMessenger.of(context).showSnackBar(
            const SnackBar(
              backgroundColor: Colors.orange,
              content: Text('Cảnh báo: Chỉ còn 5 phút làm bài!'),
            ),
          );
        }
      }
    });
  }

  @override
  void dispose() {
    _timer?.cancel();
    super.dispose();
  }

  String _formatTime(int totalSeconds) {
    final m = (totalSeconds ~/ 60).toString().padLeft(2, '0');
    final s = (totalSeconds % 60).toString().padLeft(2, '0');
    return '$m:$s';
  }

  int get _unansweredCount =>
      widget.examData.questions.where((q) => _answers[q.questionId] == null).length;

  Future<void> _confirmSubmit() async {
    final unanswered = _unansweredCount;
    final ok = await showDialog<bool>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: const Text('Xác nhận nộp bài'),
        content: Text(
          unanswered > 0
              ? 'Bạn còn $unanswered câu chưa hoàn thành. Bạn có chắc muốn nộp bài không?'
              : 'Bạn đã hoàn thành tất cả câu hỏi. Bạn muốn nộp bài ngay bây giờ?',
        ),
        actions: [
          TextButton(
            onPressed: () => Navigator.pop(ctx, false),
            child: const Text('Tiếp tục làm'),
          ),
          FilledButton(
            onPressed: () => Navigator.pop(ctx, true),
            child: const Text('Nộp bài'),
          ),
        ],
      ),
    );
    if (ok == true) {
      await _submitExam();
    }
  }

  Future<void> _submitExam({bool autoSubmitted = false}) async {
    if (_submitting) return;
    setState(() {
      _submitting = true;
      _isLocked = true;
    });
    _timer?.cancel();
    try {
      final result = await _api.submitExam(widget.examData.attemptId, _answers);
      if (!mounted) return;
      Navigator.pushReplacement(
        context,
        MaterialPageRoute(
          builder: (_) => ResultScreen(result: result),
        ),
      );
    } catch (e) {
      if (!mounted) return;
      setState(() => _submitting = false);
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text('Lỗi khi nộp bài: $e')),
      );
    }
  }

  void _openPalette() {
    showModalBottomSheet(
      context: context,
      builder: (ctx) => Padding(
        padding: const EdgeInsets.all(16),
        child: GridView.builder(
          gridDelegate: const SliverGridDelegateWithFixedCrossAxisCount(
            crossAxisCount: 6,
            mainAxisSpacing: 8,
            crossAxisSpacing: 8,
          ),
          itemCount: widget.examData.questions.length,
          itemBuilder: (_, idx) {
            final q = widget.examData.questions[idx];
            final answered = _answers[q.questionId] != null;
            final isCurrent = idx == _currentIndex;
            return InkWell(
              onTap: () {
                setState(() => _currentIndex = idx);
                Navigator.pop(ctx);
              },
              child: Container(
                alignment: Alignment.center,
                decoration: BoxDecoration(
                  color: isCurrent
                      ? const Color(0xFF1D4ED8)
                      : answered
                          ? Colors.green.shade100
                          : Colors.grey.shade200,
                  borderRadius: BorderRadius.circular(8),
                ),
                child: Text(
                  '${q.originalQuestionNumber}',
                  style: TextStyle(
                    fontWeight: FontWeight.bold,
                    color: isCurrent ? Colors.white : Colors.black87,
                  ),
                ),
              ),
            );
          },
        ),
      ),
    );
  }

  @override
  Widget build(BuildContext context) {
    final questions = widget.examData.questions;
    if (questions.isEmpty) {
      return Scaffold(
        appBar: AppBar(title: Text(widget.examData.title)),
        body: const Center(child: Text('Đề thi chưa có câu hỏi.')),
      );
    }

    final q = questions[_currentIndex];
    final selectedId = _answers[q.questionId];
    final isUrgent = _remainingSeconds <= 300;

    return Scaffold(
      appBar: AppBar(
        title: Text('Part ${q.partNumber} • Câu ${q.originalQuestionNumber}'),
        actions: [
          Container(
            margin: const EdgeInsets.symmetric(vertical: 10, horizontal: 8),
            padding: const EdgeInsets.symmetric(horizontal: 10),
            alignment: Alignment.center,
            decoration: BoxDecoration(
              color: isUrgent ? Colors.red.shade100 : Colors.blue.shade50,
              borderRadius: BorderRadius.circular(20),
            ),
            child: Text(
              _formatTime(_remainingSeconds),
              style: TextStyle(
                fontWeight: FontWeight.bold,
                color: isUrgent ? Colors.red : const Color(0xFF1D4ED8),
              ),
            ),
          ),
          IconButton(
            icon: const Icon(Icons.grid_view),
            tooltip: 'Danh sách câu hỏi',
            onPressed: _openPalette,
          ),
        ],
      ),
      body: Column(
        children: [
          LinearProgressIndicator(
            value: (_currentIndex + 1) / questions.length,
          ),
          Expanded(
            child: ListView(
              padding: const EdgeInsets.all(16),
              children: [
                if (q.passageContent != null && q.passageContent!.isNotEmpty)
                  Card(
                    color: Colors.amber.shade50,
                    margin: const EdgeInsets.only(bottom: 16),
                    child: Padding(
                      padding: const EdgeInsets.all(14),
                      child: Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          if (q.passageTitle != null)
                            Text(
                              q.passageTitle!,
                              style: const TextStyle(
                                fontWeight: FontWeight.bold,
                                fontSize: 15,
                              ),
                            ),
                          const SizedBox(height: 8),
                          Text(
                            q.passageContent!,
                            style: const TextStyle(fontSize: 14, height: 1.5),
                          ),
                        ],
                      ),
                    ),
                  ),
                Text(
                  '${q.originalQuestionNumber}. ${q.content}',
                  style: const TextStyle(
                    fontSize: 17,
                    fontWeight: FontWeight.w600,
                    height: 1.4,
                  ),
                ),
                const SizedBox(height: 16),
                ...q.options.map((opt) {
                  final isSelected = selectedId == opt.optionId;
                  return Card(
                    color: isSelected ? Colors.blue.shade50 : Colors.white,
                    shape: RoundedRectangleBorder(
                      borderRadius: BorderRadius.circular(10),
                      side: BorderSide(
                        color: isSelected
                            ? const Color(0xFF1D4ED8)
                            : Colors.grey.shade300,
                        width: isSelected ? 1.8 : 1,
                      ),
                    ),
                    child: ListTile(
                      enabled: !_isLocked,
                      leading: CircleAvatar(
                        radius: 16,
                        backgroundColor: isSelected
                            ? const Color(0xFF1D4ED8)
                            : Colors.grey.shade200,
                        child: Text(
                          opt.label,
                          style: TextStyle(
                            color: isSelected ? Colors.white : Colors.black87,
                            fontWeight: FontWeight.bold,
                          ),
                        ),
                      ),
                      title: Text(opt.content),
                      onTap: _isLocked
                          ? null
                          : () {
                              setState(() {
                                // Allow deselecting the same option
                                _answers[q.questionId] =
                                    isSelected ? null : opt.optionId;
                              });
                            },
                    ),
                  );
                }),
              ],
            ),
          ),
          SafeArea(
            child: Padding(
              padding: const EdgeInsets.all(12),
              child: Row(
                children: [
                  OutlinedButton(
                    onPressed: _currentIndex > 0
                        ? () => setState(() => _currentIndex--)
                        : null,
                    child: const Text('Trước'),
                  ),
                  const SizedBox(width: 8),
                  Expanded(
                    child: FilledButton(
                      onPressed: _submitting ? null : _confirmSubmit,
                      style: FilledButton.styleFrom(
                        backgroundColor: Colors.green.shade700,
                      ),
                      child: const Text('Nộp bài'),
                    ),
                  ),
                  const SizedBox(width: 8),
                  OutlinedButton(
                    onPressed: _currentIndex < questions.length - 1
                        ? () => setState(() => _currentIndex++)
                        : null,
                    child: const Text('Sau'),
                  ),
                ],
              ),
            ),
          ),
        ],
      ),
    );
  }
}
