using Nop.Web.Framework.Models;

namespace NopStation.Plugin.Misc.BookingSystem.Models;

public record BookingWidgetModel : BaseNopModel
{
    public int ProductId { get; set; }
    public int BookingProductConfigId { get; set; }
    public int BookingTypeId { get; set; }
    public string BookingTypeName { get; set; }
    public int MinDuration { get; set; }
    public int MaxDuration { get; set; }
    public int LeadTimeHours { get; set; }
    public int SlotLengthMinutes { get; set; }
    public decimal BasePrice { get; set; }
    public int AvailableQuantity { get; set; } = 1;
    public bool WaitlistEnabled { get; set; }

    /// <summary>True when SlotLengthMinutes &gt; 0 (appointment/event style time slots)</summary>
    public bool UsesTimeSlots { get; set; }

    /// <summary>Default booking length in minutes for timed products</summary>
    public int DefaultDurationMinutes { get; set; }

    public List<BookingAddonExtraModel> AddonExtras { get; set; } = new();
    public string ReserveActionJsonLd { get; set; }

    /// <summary>Minutes the slot stays reserved after add-to-cart until order is placed and paid</summary>
    public int CartHoldMinutes { get; set; } = 15;

    /// <summary>When false, the product page and cart skip the hold countdown</summary>
    public bool ShowHoldTimer { get; set; } = true;

    /// <summary>none, active, or expired</summary>
    public string HoldStatus { get; set; } = "none";

    public int HoldRemainingSeconds { get; set; }

    public string HoldTitle { get; set; }

    public string HoldMessage { get; set; }
}

public record BookingAddonExtraModel
{
    public int Id { get; set; }
    public string Name { get; set; }
    public decimal Price { get; set; }
    public int BillingTypeId { get; set; }
    public string BillingTypeName { get; set; }
    public bool IsRequired { get; set; }
}

public record BookingPriceCalculationRequestModel
{
    public int ProductId { get; set; }
    public string StartDate { get; set; }
    public string EndDate { get; set; }
    public List<int> SelectedAddonIds { get; set; } = new();
    public int Quantity { get; set; } = 1;
    public int GuestCount { get; set; }
}

public record BookingPriceCalculationResultModel
{
    public bool Success { get; set; }
    public decimal TotalPrice { get; set; }
    public string FormattedTotalPrice { get; set; }
    public string Message { get; set; }
}

public record BookingAddToCartRequestModel
{
    public int BookingId { get; set; }
    public int ProductId { get; set; }
    public string StartDate { get; set; }
    public string EndDate { get; set; }
    public List<int> SelectedAddonIds { get; set; } = new();
    public int Quantity { get; set; } = 1;
    public int GuestCount { get; set; }
}

public class BookingCartSelection
{
    public int ProductId { get; set; }
    public DateTime StartDateUtc { get; set; }
    public DateTime EndDateUtc { get; set; }
    public List<int> SelectedAddonIds { get; set; } = new();
    public int Quantity { get; set; } = 1;
    public int GuestCount { get; set; }
}
