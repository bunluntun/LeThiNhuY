import 'package:flutter/material.dart';
import '../models/exam_models.dart';
import '../services/api_service.dart';
import 'exam_taking_screen.dart';

class ExamListScreen extends StatefulWidget {
  const ExamListScreen({super.key});

  @override
  State<ExamListScreen> createState() => _ExamListScreenState();
}

class _ExamListScreenState extends State<ExamListScreen> {
  final _api = ApiService();
  late Future<List<ExamCard>> _future;

  @override
  void initState() {
    super.initState();
    _future = _api.getPublishedExams();
  }

  Future<void> _startExam(ExamCard card) async {
    try {
      final data = await _api.startExam(card.id);
      if (!mounted) return;
      Navigator.push(
        context,
        MaterialPageRoute(
          builder: (_) => ExamTakingScreen(examData: data),
        ),
      );
    } catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text('Lỗi khi bắt đầu thi: $e')),
      );
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: const Text('Danh sách đề thi TOEIC'),
        actions: [
          IconButton(
            icon: const Icon(Icons.refresh),
            onPressed: () => setState(() => _future = _api.getPublishedExams()),
          ),
        ],
      ),
      body: FutureBuilder<List<ExamCard>>(
        future: _future,
        builder: (context, snapshot) {
          if (snapshot.connectionState == ConnectionState.waiting) {
            return const Center(child: CircularProgressIndicator());
          }
          if (snapshot.hasError) {
            return Center(child: Text('Lỗi: ${snapshot.error}'));
          }
          final exams = snapshot.data ?? [];
          if (exams.isEmpty) {
            return const Center(
              child: Text('Hiện chưa có đề thi nào được xuất bản.'),
            );
          }
          return ListView.builder(
            padding: const EdgeInsets.all(16),
            itemCount: exams.length,
            itemBuilder: (context, index) {
              final exam = exams[index];
              return Card(
                margin: const EdgeInsets.only(bottom: 12),
                child: Padding(
                  padding: const EdgeInsets.all(16),
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text(
                        exam.title,
                        style: const TextStyle(
                          fontSize: 18,
                          fontWeight: FontWeight.bold,
                        ),
                      ),
                      const SizedBox(height: 8),
                      Row(
                        children: [
                          const Icon(Icons.timer_outlined, size: 18),
                          const SizedBox(width: 4),
                          Text('${exam.durationMinutes} phút'),
                          const SizedBox(width: 16),
                          const Icon(Icons.help_outline, size: 18),
                          const SizedBox(width: 4),
                          Text('${exam.totalQuestions} câu hỏi'),
                        ],
                      ),
                      const SizedBox(height: 12),
                      Align(
                        alignment: Alignment.centerRight,
                        child: FilledButton.icon(
                          onPressed: () => _startExam(exam),
                          icon: const Icon(Icons.play_arrow),
                          label: const Text('Bắt đầu thi'),
                        ),
                      ),
                    ],
                  ),
                ),
              );
            },
          );
        },
      ),
    );
  }
}
