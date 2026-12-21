import 'package:flutter_test/flutter_test.dart';
import 'package:toeic_reading_app/main.dart';

void main() {
  testWidgets('ToeicApp renders login screen', (WidgetTester tester) async {
    await tester.pumpWidget(const ToeicApp());
    expect(find.text('TOEIC Reading'), findsOneWidget);
    expect(find.text('Đăng nhập'), findsOneWidget);
  });
}
