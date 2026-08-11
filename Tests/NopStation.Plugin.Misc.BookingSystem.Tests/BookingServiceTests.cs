using Moq;
using Nop.Core.Caching;
using Nop.Core.Domain.Catalog;
using Nop.Data;
using NopStation.Plugin.Misc.BookingSystem.Domains;
using NopStation.Plugin.Misc.BookingSystem.Services;
using NUnit.Framework;

namespace NopStation.Plugin.Misc.BookingSystem.Tests;

[TestFixture]
public class BookingServiceTests
{
    private Mock<IRepository<BookingProductConfig>> _configRepoMock;
    private Mock<IRepository<BookingResource>> _resourceRepoMock;
    private Mock<IRepository<BookingResourceMapping>> _resourceMappingRepoMock;
    private Mock<IRepository<ResourceSchedule>> _resourceScheduleRepoMock;
    private Mock<IRepository<BookingPriceRule>> _priceRuleRepoMock;
    private Mock<IRepository<BookingAddonExtra>> _addonExtraRepoMock;
    private Mock<IRepository<BookingOrderItemDetails>> _orderItemDetailsRepoMock;
    private Mock<IRepository<BookingWaitlistEntry>> _waitlistRepoMock;
    private Mock<IRepository<Product>> _productRepoMock;

    private BookingService _bookingService;

    [SetUp]
    public void SetUp()
    {
        _configRepoMock = new Mock<IRepository<BookingProductConfig>>();
        _resourceRepoMock = new Mock<IRepository<BookingResource>>();
        _resourceMappingRepoMock = new Mock<IRepository<BookingResourceMapping>>();
        _resourceScheduleRepoMock = new Mock<IRepository<ResourceSchedule>>();
        _priceRuleRepoMock = new Mock<IRepository<BookingPriceRule>>();
        _addonExtraRepoMock = new Mock<IRepository<BookingAddonExtra>>();
        _orderItemDetailsRepoMock = new Mock<IRepository<BookingOrderItemDetails>>();
        _waitlistRepoMock = new Mock<IRepository<BookingWaitlistEntry>>();
        _productRepoMock = new Mock<IRepository<Product>>();

        _bookingService = new BookingService(
            _configRepoMock.Object,
            _resourceRepoMock.Object,
            _resourceMappingRepoMock.Object,
            _resourceScheduleRepoMock.Object,
            _priceRuleRepoMock.Object,
            _addonExtraRepoMock.Object,
            _orderItemDetailsRepoMock.Object,
            _waitlistRepoMock.Object,
            _productRepoMock.Object
        );
    }

    [Test]
    public async Task CalculateBookingPriceAsync_BaseProductPrice_CalculatesCorrectly()
    {
        // Arrange
        int productId = 10;
        var product = new Product { Id = productId, Price = 100m };
        var config = new BookingProductConfig
        {
            Id = 1,
            ProductId = productId,
            BookingType = BookingType.Rental,
            Enabled = true
        };

        _productRepoMock.Setup(r => r.GetByIdAsync(It.IsAny<int?>(), It.IsAny<Func<ICacheKeyService, CacheKey>>(), It.IsAny<bool>(), It.IsAny<bool>()))
            .ReturnsAsync(product);

        _configRepoMock.Setup(r => r.Table)
            .Returns(new List<BookingProductConfig> { config }.AsQueryable());

        _priceRuleRepoMock.Setup(r => r.Table)
            .Returns(new List<BookingPriceRule>().AsQueryable());

        _addonExtraRepoMock.Setup(r => r.Table)
            .Returns(new List<BookingAddonExtra>().AsQueryable());

        var start = DateTime.UtcNow.AddDays(1);
        var end = start.AddDays(2); // 2 days rental

        // Act
        var total = await _bookingService.CalculateBookingPriceAsync(productId, start, end, new List<int>(), 1);

        // Assert: 100 base * 2 days = 200
        Assert.That(total, Is.EqualTo(200m));
    }
}
