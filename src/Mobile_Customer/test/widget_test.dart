import 'package:flutter_test/flutter_test.dart';
import 'package:mobile_customer/core/config/app_config.dart';

void main() {
  test('policy URL uses the development web host by default', () {
    expect(AppConfig.policyUrl, 'http://localhost:5173/chinh-sach-chung');
  });
}
