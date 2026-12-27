import 'package:flutter/material.dart';
import 'package:intl/intl.dart';

import '../../../core/theme/app_colors.dart';
import '../../../core/theme/app_text_styles.dart';
import '../models/store_booking_model.dart';
import '../screens/booking_detail_screen.dart';
import '../services/store_booking_api.dart';
import 'booking_card.dart';

class BookingListTab extends StatefulWidget {
  final String? status;
  final DateTime? startDate;
  final DateTime? endDate;
  final int? staffId;
  final bool isCalendarView;
  final DateTime calendarDate;
  final bool isWeekCalendar;
  final ValueChanged<DateTime> onCalendarDateChanged;
  final ValueChanged<bool> onCalendarModeChanged;

  const BookingListTab({
    super.key,
    this.status,
    this.startDate,
    this.endDate,
    this.staffId,
    this.isCalendarView = false,
    required this.calendarDate,
    required this.isWeekCalendar,
    required this.onCalendarDateChanged,
    required this.onCalendarModeChanged,
  });

  @override
  State<BookingListTab> createState() => _BookingListTabState();
}

class _BookingListTabState extends State<BookingListTab>
    with AutomaticKeepAliveClientMixin {
  bool _isLoading = true;
  List<StoreBookingListModel> _bookings = [];

  @override
  bool get wantKeepAlive => true;

  DateTime get _rangeStart {
    if (!widget.isWeekCalendar) return widget.calendarDate;
    return DateUtils.dateOnly(
      widget.calendarDate.subtract(
        Duration(days: widget.calendarDate.weekday - 1),
      ),
    );
  }

  DateTime get _rangeEnd => widget.isWeekCalendar
      ? _rangeStart.add(const Duration(days: 6))
      : widget.calendarDate;

  @override
  void initState() {
    super.initState();
    _loadData();
  }

  @override
  void didUpdateWidget(covariant BookingListTab oldWidget) {
    super.didUpdateWidget(oldWidget);
    if (oldWidget.startDate != widget.startDate ||
        oldWidget.endDate != widget.endDate ||
        oldWidget.staffId != widget.staffId ||
        oldWidget.status != widget.status ||
        oldWidget.isCalendarView != widget.isCalendarView ||
        oldWidget.calendarDate != widget.calendarDate ||
        oldWidget.isWeekCalendar != widget.isWeekCalendar) {
      _loadData();
    }
  }

  Future<void> _loadData() async {
    if (!mounted) return;
    setState(() => _isLoading = true);

    try {
      List<StoreBookingListModel> data;
      if (widget.isCalendarView) {
        data = await StoreBookingApi.getCalendarBookings(
          fromDate: _rangeStart,
          toDate: _rangeEnd,
          staffId: widget.staffId,
        );
        data = data.where(_matchesStatus).toList();
      } else if (widget.status == 'Pending_And_Deposit') {
        final results = await Future.wait([
          StoreBookingApi.getBookings(
            status: 'Pending',
            startDate: widget.startDate,
            endDate: widget.endDate,
            staffId: widget.staffId,
          ),
          StoreBookingApi.getBookings(
            status: 'DepositPaid',
            startDate: widget.startDate,
            endDate: widget.endDate,
            staffId: widget.staffId,
          ),
        ]);

        data = [...results[0], ...results[1]]
          ..sort((a, b) => b.createdAt.compareTo(a.createdAt));
      } else {
        data = await StoreBookingApi.getBookings(
          status: widget.status,
          startDate: widget.startDate,
          endDate: widget.endDate,
          staffId: widget.staffId,
        );
      }

      if (mounted) {
        setState(() {
          _bookings = data;
          _isLoading = false;
        });
      }
    } catch (e) {
      if (mounted) {
        setState(() => _isLoading = false);
        debugPrint('Lỗi tải đơn đặt lịch: $e');
      }
    }
  }

  bool _matchesStatus(StoreBookingListModel booking) {
    final status = widget.status?.toLowerCase();
    if (status == null) return true;
    if (status == 'pending_and_deposit') {
      return booking.status.toLowerCase() == 'pending' ||
          booking.status.toLowerCase() == 'depositpaid';
    }
    return booking.status.toLowerCase() == status;
  }

  void _moveCalendar(int direction) {
    widget.onCalendarDateChanged(
      widget.calendarDate.add(
        Duration(days: direction * (widget.isWeekCalendar ? 7 : 1)),
      ),
    );
  }

  void _selectCalendarMode(bool isWeek) {
    if (widget.isWeekCalendar == isWeek) return;
    widget.onCalendarModeChanged(isWeek);
  }

  void _goToToday() {
    final today = DateUtils.dateOnly(DateTime.now());
    if (widget.calendarDate == today) return;
    widget.onCalendarDateChanged(today);
  }

  @override
  Widget build(BuildContext context) {
    super.build(context);
    return Scaffold(
      backgroundColor: Colors.transparent,
      body: RefreshIndicator(
        onRefresh: _loadData,
        color: AppColors.primary,
        child: widget.isCalendarView
            ? _buildCalendarBody()
            : _isLoading
            ? Center(child: CircularProgressIndicator(color: AppColors.primary))
            : _buildListBody(),
      ),
    );
  }

  Widget _buildListBody() {
    if (_bookings.isEmpty) {
      return ListView(
        physics: const AlwaysScrollableScrollPhysics(
          parent: BouncingScrollPhysics(),
        ),
        children: [
          const SizedBox(height: 200),
          Center(
            child: Text(
              'Không có đơn đặt lịch nào.',
              style: AppTextStyles.labelSmall,
            ),
          ),
        ],
      );
    }

    return ListView.builder(
      physics: const AlwaysScrollableScrollPhysics(
        parent: BouncingScrollPhysics(),
      ),
      padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 12),
      itemCount: _bookings.length,
      itemBuilder: (context, index) => _buildBookingCard(_bookings[index]),
    );
  }

  Widget _buildCalendarBody() {
    return Column(
      children: [
        _buildCalendarControls(),
        Expanded(
          child: _isLoading
              ? Center(
                  child: CircularProgressIndicator(color: AppColors.primary),
                )
              : _buildCalendarEvents(),
        ),
      ],
    );
  }

  Widget _buildCalendarControls() {
    final rangeLabel = widget.isWeekCalendar
        ? '${DateFormat('dd/MM').format(_rangeStart)} - ${DateFormat('dd/MM/yyyy').format(_rangeEnd)}'
        : '${_weekdayName(widget.calendarDate.weekday)}, ${DateFormat('dd/MM/yyyy').format(widget.calendarDate)}';

    return Container(
      color: AppColors.white,
      padding: const EdgeInsets.fromLTRB(12, 8, 12, 12),
      child: Column(
        children: [
          SegmentedButton<bool>(
            segments: const [
              ButtonSegment<bool>(
                value: false,
                icon: Icon(Icons.today_outlined),
                label: Text('Ngày'),
              ),
              ButtonSegment<bool>(
                value: true,
                icon: Icon(Icons.view_week_outlined),
                label: Text('Tuần'),
              ),
            ],
            selected: {widget.isWeekCalendar},
            onSelectionChanged: (selection) =>
                _selectCalendarMode(selection.first),
          ),
          const SizedBox(height: 8),
          Row(
            children: [
              IconButton(
                tooltip: 'Trước',
                onPressed: () => _moveCalendar(-1),
                icon: const Icon(Icons.chevron_left),
              ),
              Expanded(
                child: Text(
                  rangeLabel,
                  textAlign: TextAlign.center,
                  style: AppTextStyles.bodyText.copyWith(
                    fontWeight: FontWeight.bold,
                    color: AppColors.textMain,
                  ),
                ),
              ),
              IconButton(
                tooltip: 'Hôm nay',
                onPressed: _goToToday,
                icon: const Icon(Icons.today_outlined),
              ),
              IconButton(
                tooltip: 'Sau',
                onPressed: () => _moveCalendar(1),
                icon: const Icon(Icons.chevron_right),
              ),
            ],
          ),
          if (widget.isWeekCalendar) _buildWeekDayPicker(),
        ],
      ),
    );
  }

  Widget _buildWeekDayPicker() {
    const weekdayLabels = ['T2', 'T3', 'T4', 'T5', 'T6', 'T7', 'CN'];
    return SingleChildScrollView(
      scrollDirection: Axis.horizontal,
      child: Row(
        children: List.generate(7, (index) {
          final date = _rangeStart.add(Duration(days: index));
          final isSelected = DateUtils.isSameDay(date, widget.calendarDate);
          final isToday = DateUtils.isSameDay(date, DateTime.now());
          return Padding(
            padding: const EdgeInsets.symmetric(horizontal: 3),
            child: InkWell(
              borderRadius: BorderRadius.circular(12),
              onTap: () {
                if (DateUtils.isSameDay(date, widget.calendarDate)) return;
                widget.onCalendarDateChanged(date);
              },
              child: Container(
                width: 42,
                padding: const EdgeInsets.symmetric(vertical: 7),
                decoration: BoxDecoration(
                  color: isSelected ? AppColors.primary : Colors.transparent,
                  borderRadius: BorderRadius.circular(12),
                  border: isToday && !isSelected
                      ? Border.all(color: AppColors.primary)
                      : null,
                ),
                child: Column(
                  children: [
                    Text(
                      weekdayLabels[index],
                      style: AppTextStyles.labelSmall.copyWith(
                        color: isSelected ? AppColors.white : AppColors.textSub,
                      ),
                    ),
                    const SizedBox(height: 2),
                    Text(
                      '${date.day}',
                      style: AppTextStyles.bodyText.copyWith(
                        color: isSelected
                            ? AppColors.white
                            : AppColors.textMain,
                        fontWeight: FontWeight.bold,
                      ),
                    ),
                  ],
                ),
              ),
            ),
          );
        }),
      ),
    );
  }

  Widget _buildCalendarEvents() {
    final grouped = _groupBookingsByAppointment();
    if (grouped.isEmpty) {
      return ListView(
        physics: const AlwaysScrollableScrollPhysics(
          parent: BouncingScrollPhysics(),
        ),
        padding: const EdgeInsets.all(24),
        children: [
          const SizedBox(height: 72),
          Icon(
            Icons.event_busy_outlined,
            size: 44,
            color: AppColors.textSub.withValues(alpha: 0.6),
          ),
          const SizedBox(height: 12),
          Center(
            child: Text(
              'Không có lịch hẹn trong khoảng thời gian này.',
              textAlign: TextAlign.center,
              style: AppTextStyles.labelSmall,
            ),
          ),
        ],
      );
    }

    final dates = grouped.keys.toList()..sort();
    return ListView(
      physics: const AlwaysScrollableScrollPhysics(
        parent: BouncingScrollPhysics(),
      ),
      padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 12),
      children: [
        for (final date in dates) ...[
          Padding(
            padding: const EdgeInsets.only(top: 10, bottom: 6),
            child: Text(
              '${_weekdayName(date.weekday)}, ${DateFormat('dd/MM/yyyy').format(date)}',
              style: AppTextStyles.bodyText.copyWith(
                color: AppColors.primary,
                fontWeight: FontWeight.bold,
              ),
            ),
          ),
          for (final time in grouped[date]!.keys.toList()..sort())
            _buildTimeGroup(time, grouped[date]![time]!),
        ],
      ],
    );
  }

  Map<DateTime, Map<String, List<_CalendarBooking>>>
  _groupBookingsByAppointment() {
    final grouped = <DateTime, Map<String, List<_CalendarBooking>>>{};
    for (final booking in _bookings) {
      final detailsByDate = <DateTime, List<BookingServiceModel>>{};
      for (final detail in booking.appointmentDetails) {
        final date = DateUtils.dateOnly(detail.appointmentDate);
        if (date.isBefore(_rangeStart) || date.isAfter(_rangeEnd)) continue;
        detailsByDate.putIfAbsent(date, () => []).add(detail);
      }

      for (final entry in detailsByDate.entries) {
        final calendarBooking = _CalendarBooking(booking, entry.value);
        final timeGroups = grouped.putIfAbsent(entry.key, () => {});
        timeGroups
            .putIfAbsent(calendarBooking.timeRange, () => [])
            .add(calendarBooking);
      }
    }
    return grouped;
  }

  Widget _buildTimeGroup(String time, List<_CalendarBooking> bookings) {
    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Padding(
          padding: const EdgeInsets.only(top: 4, bottom: 2),
          child: Row(
            children: [
              const Icon(Icons.access_time, size: 15, color: AppColors.textSub),
              const SizedBox(width: 5),
              Text(
                time,
                style: AppTextStyles.labelSmall.copyWith(
                  color: AppColors.textMain,
                  fontWeight: FontWeight.w600,
                ),
              ),
            ],
          ),
        ),
        for (final appointment in bookings)
          Padding(
            padding: const EdgeInsets.only(left: 14),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                if (appointment.serviceNames.isNotEmpty ||
                    appointment.staffNames.isNotEmpty)
                  Padding(
                    padding: const EdgeInsets.only(bottom: 2),
                    child: Text(
                      [
                        if (appointment.serviceNames.isNotEmpty)
                          appointment.serviceNames,
                        if (appointment.staffNames.isNotEmpty)
                          'NV: ${appointment.staffNames}',
                      ].join(' • '),
                      style: AppTextStyles.labelSmall.copyWith(
                        color: AppColors.textSub,
                      ),
                      maxLines: 1,
                      overflow: TextOverflow.ellipsis,
                    ),
                  ),
                _buildBookingCard(appointment.booking, showCreatedAt: false),
              ],
            ),
          ),
      ],
    );
  }

  String _weekdayName(int weekday) {
    const names = [
      'Thứ 2',
      'Thứ 3',
      'Thứ 4',
      'Thứ 5',
      'Thứ 6',
      'Thứ 7',
      'Chủ nhật',
    ];
    return names[weekday - 1];
  }

  Widget _buildBookingCard(
    StoreBookingListModel booking, {
    bool showCreatedAt = true,
  }) {
    return BookingCard(
      key: ValueKey(booking.id),
      booking: booking,
      showCreatedAt: showCreatedAt,
      onTap: () {
        Navigator.push(
          context,
          MaterialPageRoute(
            builder: (context) => BookingDetailScreen(bookingId: booking.id),
          ),
        );
      },
    );
  }
}

class _CalendarBooking {
  final StoreBookingListModel booking;
  final List<BookingServiceModel> details;

  const _CalendarBooking(this.booking, this.details);

  String get timeRange {
    final starts = details.map((detail) => detail.startTime).toList()..sort();
    final ends = details.map((detail) => detail.endTime).toList()..sort();
    final start = _formatTime(starts.first);
    final end = _formatTime(ends.last);
    return start == end ? start : '$start - $end';
  }

  String get serviceNames => details
      .map((detail) => detail.serviceName)
      .where((name) => name.isNotEmpty)
      .toSet()
      .join(', ');

  String get staffNames => details
      .map((detail) => detail.staffName)
      .whereType<String>()
      .where((name) => name.isNotEmpty)
      .toSet()
      .join(', ');

  static String _formatTime(String time) {
    final isoTime = RegExp(r'(?:T| )(\d{2}:\d{2})').firstMatch(time);
    if (isoTime != null) return isoTime.group(1)!;
    return time.length >= 5 ? time.substring(0, 5) : time;
  }
}
