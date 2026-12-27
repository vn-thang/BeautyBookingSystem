class AppConfig {
  static const _configuredWebBaseUrl = String.fromEnvironment(
    'WEB_BASE_URL',
    defaultValue: 'http://localhost:5173',
  );

  static const policyUrl = '$_configuredWebBaseUrl/chinh-sach-chung';
}
