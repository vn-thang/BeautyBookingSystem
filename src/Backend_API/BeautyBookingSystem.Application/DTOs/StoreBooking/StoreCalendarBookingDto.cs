namespace BeautyBookingSystem.Application.DTOs.StoreBooking;

public sealed class StoreCalendarBookingDto
{
    public int Id { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;
    public string? AvatarUrl { get; set; }
    public decimal FinalPrice { get; set; }
    public string Status { get; set; } = string.Empty;
    public List<StoreCalendarAppointmentDto> Appointments { get; set; } = [];
}

public sealed class StoreCalendarAppointmentDto
{
    public DateTime AppointmentDate { get; set; }
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
    public int? StaffId { get; set; }
    public string? StaffName { get; set; }
    public string ServiceName { get; set; } = string.Empty;
}
