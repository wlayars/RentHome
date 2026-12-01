namespace RentHome.Models;

public sealed class BookingListing
{
    public int BookingId { get; init; }
    public int PropertyId { get; init; }
    public string PropertyTitle { get; init; } = "";
    public string City { get; init; } = "";
    public string Address { get; init; } = "";
    public DateTime CheckIn { get; init; }
    public DateTime CheckOut { get; init; }
    public int Nights { get; init; }
    public decimal PricePerNight { get; init; }
    public decimal ServiceFee { get; init; }
    public decimal TotalPrice { get; init; }
    public string Status { get; init; } = "";
    public DateTime CreatedAt { get; init; }
    public string StatusDisplay => Status switch
    {
        "Pending" => "Ожидает подтверждения", "Confirmed" => "Подтверждено", "Paid" => "Оплачено",
        "Completed" => "Завершено", "Cancelled" => "Отменено", "Rejected" => "Отклонено", _ => Status
    };
}
