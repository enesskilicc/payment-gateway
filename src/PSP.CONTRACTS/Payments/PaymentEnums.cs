using System.Text.Json.Serialization;

namespace PSP.CONTRACTS.Payments;

[JsonConverter(typeof(JsonStringEnumConverter<CaptureMethod>))]
public enum CaptureMethod
{
    Automatic = 1,
    Manual = 2
}

[JsonConverter(typeof(JsonStringEnumConverter<ItemType>))]
public enum ItemType
{
    Digital = 1,
    Service = 2,
    Physical = 3,
    Other = 4
}

[JsonConverter(typeof(JsonStringEnumConverter<PaymentChannel>))]
public enum PaymentChannel
{
    Web = 1,
    Mobile = 2
}

[JsonConverter(typeof(JsonStringEnumConverter<PaymentMethod>))]
public enum PaymentMethod
{
    Card = 1,
    Wallet = 2
}

[JsonConverter(typeof(JsonStringEnumConverter<PaymentStatus>))]
public enum PaymentStatus
{
    Pending = 1,
    Authorized = 2,
    Captured = 3,
    Voided = 4,
    Refunded = 5,
    Failed = 6,
    PartiallyRefunded = 7,
    Expired = 8,
    Processing = 9
}
