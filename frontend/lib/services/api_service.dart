import 'dart:convert';
import 'package:http/http.dart' as http;
import '../models/exam_models.dart';

class ApiService {
  // On Android Emulator, localhost of host machine is 10.0.2.2
  static String baseUrl = 'https://10.0.2.2:44312';
  static String? _accessToken;

  Map<String, String> get _headers => {
        'Content-Type': 'application/json',
        if (_accessToken != null) 'Authorization': 'Bearer $_accessToken',
      };

  Future<bool> login(String username, String password) async {
    final uri = Uri.parse('$baseUrl/api/TokenAuth/Authenticate');
    final resp = await http.post(
      uri,
      headers: {'Content-Type': 'application/json'},
      body: jsonEncode({
        'userNameOrEmailAddress': username,
        'password': password,
      }),
    );
    if (resp.statusCode == 200) {
      final data = jsonDecode(resp.body) as Map<String, dynamic>;
      final result = data['result'] as Map<String, dynamic>?;
      if (result != null && result['accessToken'] != null) {
        _accessToken = result['accessToken'] as String;
        return true;
      }
    }
    return false;
  }

  Future<List<ExamCard>> getPublishedExams() async {
    final uri = Uri.parse(
        '$baseUrl/api/services/app/StudentExam/GetPublishedExams');
    final resp = await http.get(uri, headers: _headers);
    if (resp.statusCode == 200) {
      final data = jsonDecode(resp.body) as Map<String, dynamic>;
      final list = data['result'] as List<dynamic>? ?? [];
      return list
          .map((e) => ExamCard.fromJson(e as Map<String, dynamic>))
          .toList();
    }
    throw Exception('Không thể tải danh sách đề thi (${resp.statusCode})');
  }

  Future<StartExamData> startExam(int examId) async {
    final uri = Uri.parse(
        '$baseUrl/api/services/app/StudentExam/StartExam?examId=$examId');
    final resp = await http.post(uri, headers: _headers);
    if (resp.statusCode == 200) {
      final data = jsonDecode(resp.body) as Map<String, dynamic>;
      return StartExamData.fromJson(data['result'] as Map<String, dynamic>);
    }
    throw Exception('Không thể bắt đầu làm bài (${resp.statusCode})');
  }

  Future<ExamResult> submitExam(
      int attemptId, Map<int, int?> selectedAnswers) async {
    final uri =
        Uri.parse('$baseUrl/api/services/app/StudentExam/SubmitExam');
    final answers = selectedAnswers.entries
        .map((e) => {'questionId': e.key, 'selectedOptionId': e.value})
        .toList();

    final resp = await http.post(
      uri,
      headers: _headers,
      body: jsonEncode({
        'attemptId': attemptId,
        'answers': answers,
      }),
    );
    if (resp.statusCode == 200) {
      final data = jsonDecode(resp.body) as Map<String, dynamic>;
      return ExamResult.fromJson(data['result'] as Map<String, dynamic>);
    }
    throw Exception('Không thể nộp bài (${resp.statusCode})');
  }
}
