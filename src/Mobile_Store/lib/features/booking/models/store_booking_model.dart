class StoreBookingListModel {
  final int id;
  final String customerName;
  final String customerPhone;
  final String? avatarUrl;
  final double finalPrice;
  final String status;
  final DateTime createdAt;
  final List<BookingServiceModel> appointmentDetails;

  StoreBookingListModel({
    required this.id,
    required this.customerName,
    required this.customerPhone,
    this.avatarUrl,
    required this.finalPrice,
    required this.status,
    required this.createdAt,
    this.appointmentDetails = const [],
  });

  factory StoreBookingListModel.fromJson(Map<String, dynamic> json) {
    final rawAppointmentDetails =
        json['appointmentDetails'] ??
        json['appointments'] ??
        json['services'] ??
        json['bookingDetails'];
    final appointmentDetails = rawAppointmentDetails is List
        ? rawAppointmentDetails
              .whereType<Map>()
              .map(
                (item) => BookingServiceModel.fromJson(
                  Map<String, dynamic>.from(item),
                ),
              )
              .toList()
        : <BookingServiceModel>[];

    return StoreBookingListModel(
      id: json['id'] ?? 0,
      customerName: json['customerName'] ?? '',
      customerPhone: json['customerPhone'] ?? '',
      avatarUrl: json['avatarUrl'],
      finalPrice: (json['finalPrice'] ?? 0).toDouble(),
      status: json['status'] ?? '',
      createdAt: DateTime.parse(json['createdAt']),
      appointmentDetails: appointmentDetails,
    );
  }
}

class StoreBookingDetailModel extends StoreBookingListModel {
  final String? customerNote;
  final double totalPrice;
  final double discountAmount;
  final double depositAmount;
  final double remainingAmount;

  final String? cancelReason;
  final String? cancelledBy;
  final int? paymentId;
  final List<BookingServiceModel> services;

  StoreBookingDetailModel({
    required super.id,
    required super.customerName,
    required super.customerPhone,
    super.avatarUrl,
    required super.finalPrice,
    required super.status,
    required super.createdAt,
    this.customerNote,
    required this.totalPrice,
    required this.discountAmount,
    required this.depositAmount,
    required this.remainingAmount,

    this.cancelReason,
    this.cancelledBy,
    required this.services,
    this.paymentId,
  }) : super(appointmentDetails: services);

  double get totalPaid => finalPrice - remainingAmount;

  double get extraPaid => (totalPaid - depositAmount).clamp(0, double.infinity);

  bool get hasDeposit => depositAmount > 0;

  bool get hasExtraPaid => extraPaid > 0;

  bool get hasAnyPayment => totalPaid > 0;

  bool get isFullyPaid => remainingAmount <= 0;

  bool get shouldWarnBeforeCancel => hasDeposit || hasExtraPaid;

  factory StoreBookingDetailModel.fromJson(Map<String, dynamic> json) {
    var servicesList = json['services'] as List? ?? [];
    return StoreBookingDetailModel(
      id: json['id'] ?? 0,
      customerName: json['customerName'] ?? '',
      customerPhone: json['customerPhone'] ?? '',
      avatarUrl: json['avatarUrl'],
      finalPrice: (json['finalPrice'] ?? 0).toDouble(),
      status: json['status'] ?? '',
      createdAt: DateTime.parse(json['createdAt']),
      services: servicesList
          .map(
            (e) => BookingServiceModel.fromJson(Map<String, dynamic>.from(e)),
          )
          .toList(),
      customerNote: json['customerNote'],
      totalPrice: (json['totalPrice'] ?? 0).toDouble(),
      discountAmount: (json['discountAmount'] ?? 0).toDouble(),

      // 3. Parse dữ liệu từ JSON gửi về
      depositAmount: (json['depositAmount'] ?? 0).toDouble(),
      remainingAmount: (json['remainingAmount'] ?? 0).toDouble(),

      cancelReason: json['cancelReason'],
      cancelledBy: json['cancelledBy'],
      paymentId: json['paymentId'],
    );
  }
}

class BookingServiceModel {
  final int bookingDetailId;
  final String serviceName;
  final DateTime appointmentDate;
  final String startTime;
  final String endTime;
  final double price;
  final int? staffId;
  final String? staffName;
  final String detailStatus;

  BookingServiceModel({
    required this.bookingDetailId,
    required this.serviceName,
    required this.appointmentDate,
    required this.startTime,
    required this.endTime,
    required this.price,
    this.staffId,
    this.staffName,
    required this.detailStatus,
  });

  factory BookingServiceModel.fromJson(Map<String, dynamic> json) {
    return BookingServiceModel(
      bookingDetailId: json['bookingDetailId'] ?? 0,
      serviceName: json['serviceName'] ?? '',
      appointmentDate: _parseAppointmentDate(json['appointmentDate']),
      startTime: json['startTime'] ?? '',
      endTime: json['endTime'] ?? '',
      price: (json['price'] ?? 0).toDouble(),
      staffId: json['staffId'],
      staffName: json['staffName'],
      detailStatus: json['detailStatus'] ?? '',
    );
  }

  static DateTime _parseAppointmentDate(dynamic value) {
    final dateText = value.toString();
    if (dateText.length >= 10) {
      final date = DateTime.tryParse(dateText.substring(0, 10));
      if (date != null) return date;
    }
    return DateTime.parse(dateText);
  }
}

class AvailableStaffModel {
  final int id;
  final String fullName;
  final String? avatarUrl;
  final String position;

  AvailableStaffModel({
    required this.id,
    required this.fullName,
    this.avatarUrl,
    required this.position,
  });

  factory AvailableStaffModel.fromJson(Map<String, dynamic> json) {
    return AvailableStaffModel(
      id: json['id'] ?? 0,
      fullName: json['fullName'] ?? '',
      avatarUrl: json['avatarUrl'],
      position: json['position'] ?? '',
    );
  }
}
