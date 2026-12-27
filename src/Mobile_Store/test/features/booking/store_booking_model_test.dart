import 'package:flutter_test/flutter_test.dart';
import 'package:mobile_store/features/booking/models/store_booking_model.dart';

void main() {
  group('StoreBookingListModel', () {
    test('parses calendar appointment details from the calendar response', () {
      final booking = StoreBookingListModel.fromJson({
        'id': 42,
        'customerName': 'Customer',
        'customerPhone': '0123456789',
        'finalPrice': 250000,
        'status': 'Confirmed',
        'createdAt': '2026-12-01T08:00:00',
        'appointments': [
          {
            'appointmentDate': '2026-12-14T00:00:00+07:00',
            'startTime': '2026-12-14T09:30:00+07:00',
            'endTime': '2026-12-14T10:15:00+07:00',
            'staffId': 7,
            'staffName': 'Staff member',
            'serviceName': 'Hair styling',
          },
        ],
      });

      expect(booking.appointmentDetails, hasLength(1));
      expect(
        booking.appointmentDetails.single.appointmentDate,
        DateTime(2026, 12, 14),
      );
      expect(
        booking.appointmentDetails.single.startTime,
        '2026-12-14T09:30:00+07:00',
      );
      expect(
        booking.appointmentDetails.single.endTime,
        '2026-12-14T10:15:00+07:00',
      );
      expect(booking.appointmentDetails.single.staffName, 'Staff member');
      expect(booking.appointmentDetails.single.serviceName, 'Hair styling');
    });

    test('keeps list bookings without calendar appointment details valid', () {
      final booking = StoreBookingListModel.fromJson({
        'id': 42,
        'customerName': 'Customer',
        'customerPhone': '0123456789',
        'finalPrice': 250000,
        'status': 'Confirmed',
        'createdAt': '2026-12-01T08:00:00',
      });

      expect(booking.appointmentDetails, isEmpty);
    });
  });
}
