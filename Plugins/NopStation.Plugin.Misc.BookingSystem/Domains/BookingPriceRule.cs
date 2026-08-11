using Nop.Core;

namespace NopStation.Plugin.Misc.BookingSystem.Domains;

/// <summary>
/// Represents a dynamic pricing / deposit rule attached to a booking product configuration
/// </summary>
public class BookingPriceRule : BaseEntity
{
    /// <summary>Gets or sets the booking product configuration identifier this rule belongs to</summary>
    public int BookingProductConfigId { get; set; }

    /// <summary>Gets or sets the rule name (e.g. "Weekend surcharge", "7+ day discount")</summary>
    public string Name { get; set; }

    /// <summary>Gets or sets the rule type identifier</summary>
    public int RuleTypeId { get; set; }

    /// <summary>Gets or sets the rule type</summary>
    public PriceRuleType RuleType
    {
        get => (PriceRuleType)RuleTypeId;
        set => RuleTypeId = (int)value;
    }

    /// <summary>Gets or sets the rule value. Percent for percentage rules; fixed amount for amount/deposit rules.</summary>
    public decimal Value { get; set; }

    /// <summary>Gets or sets the minimum booking duration required for the rule to apply. 0 means always applicable.</summary>
    public int MinDuration { get; set; }

    /// <summary>Gets or sets the day of week this rule applies to (null = any day). Used for weekend surcharges.</summary>
    public int? DayOfWeek { get; set; }

    /// <summary>Gets or sets the season start date (UTC). Null means no seasonal restriction.</summary>
    public DateTime? SeasonStartUtc { get; set; }

    /// <summary>Gets or sets the season end date (UTC). Null means no seasonal restriction.</summary>
    public DateTime? SeasonEndUtc { get; set; }

    /// <summary>Gets or sets the display order (lower is evaluated first)</summary>
    public int DisplayOrder { get; set; }

    /// <summary>Gets or sets a value indicating whether the rule is active</summary>
    public bool Active { get; set; } = true;
}
