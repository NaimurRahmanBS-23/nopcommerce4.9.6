using Nop.Web.Framework.Models;

namespace NopStation.Plugin.Misc.BookingSystem.Models;

public record BookingCartHoldNoticeModel : BaseNopModel
{
    public string Title { get; set; }

    public string WarningText { get; set; }

    public bool HasExpiredItems { get; set; }

    public IList<BookingCartHoldLineModel> Items { get; set; } = new List<BookingCartHoldLineModel>();

    public string ItemsJson { get; set; }
}

public record BookingCartHoldLineModel : BaseNopModel
{
    public int ShoppingCartItemId { get; set; }

    public int ProductId { get; set; }

    public string ProductName { get; set; }

    public string ProductUrl { get; set; }

    public string SlotSummary { get; set; }

    public string QuantitySummary { get; set; }

    public string AddonsSummary { get; set; }

    public int RemainingSeconds { get; set; }

    public bool ShowTimer { get; set; }

    public bool Expired { get; set; }
}
