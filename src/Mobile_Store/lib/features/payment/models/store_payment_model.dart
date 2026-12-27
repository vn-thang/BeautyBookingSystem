class StorePaymentModel {
  final int id;
  final int bookingId;
  final String customerName;
  final String paymentMethod;
  final String paymentType;
  final double amount;
  final String status;
  final String? transactionId;
  final DateTime? paidAt;
  final DateTime? refundedAt;
  final String? refundReason;
  final String? refundResponseCode;
  final String? refundResponseMessage;
  final String bookingStatus;

  StorePaymentModel({
    required this.id,
    required this.bookingId,
    required this.customerName,
    required this.paymentMethod,
    required this.paymentType,
    required this.amount,
    required this.status,
    this.transactionId,
    this.paidAt,
    this.refundedAt,
    this.refundReason,
    this.refundResponseCode,
    this.refundResponseMessage,
    required this.bookingStatus,
  });

  factory StorePaymentModel.fromJson(Map<String, dynamic> json) {
    return StorePaymentModel(
      id: json['id'] ?? 0,
      bookingId: json['bookingId'] ?? 0,
      customerName: json['customerName'] ?? 'Khách vãng lai',
      paymentMethod: json['paymentMethod'] ?? 'Cash',
      paymentType: json['paymentType'] ?? '',
      amount: (json['amount'] ?? 0).toDouble(),
      status: json['status'] ?? 'Pending',
      transactionId: json['transactionId'],
      paidAt: json['paidAt'] != null ? DateTime.tryParse(json['paidAt']) : null,
      refundedAt: json['refundedAt'] != null
          ? DateTime.tryParse(json['refundedAt'])
          : null,
      refundReason: json['refundReason'],
      refundResponseCode: json['refundResponseCode'],
      refundResponseMessage: json['refundResponseMessage'],
      bookingStatus: json['bookingStatus']?.toString() ?? '',
    );
  }
}
