using Moq;
using Nop.Data;
using NopStation.Plugin.Misc.BookingSystem.Domains;
using NopStation.Plugin.Misc.BookingSystem.Services;
using NUnit.Framework;

namespace NopStation.Plugin.Misc.BookingSystem.Tests;

[TestFixture]
public class QRScanServiceTests
{
    private Mock<IRepository<QRCodePass>> _passRepoMock;
    private Mock<IRepository<ScanLog>> _scanLogRepoMock;
    private Mock<IRepository<BookingOrderItemDetails>> _orderItemDetailsRepoMock;
    private BookingSystemSettings _settings;
    private QRScanService _qrScanService;

    [SetUp]
    public void SetUp()
    {
        _passRepoMock = new Mock<IRepository<QRCodePass>>();
        _scanLogRepoMock = new Mock<IRepository<ScanLog>>();
        _orderItemDetailsRepoMock = new Mock<IRepository<BookingOrderItemDetails>>();

        _settings = new BookingSystemSettings
        {
            QRCodeSecretKey = "UnitTestSecretKey123"
        };

        _qrScanService = new QRScanService(
            _passRepoMock.Object,
            _scanLogRepoMock.Object,
            _orderItemDetailsRepoMock.Object,
            _settings
        );
    }

    [Test]
    public void ValidateScannedToken_TamperedSignature_ReturnsInvalid()
    {
        // Arrange
        var passGuid = "abc123guid";
        var pass = new QRCodePass
        {
            Id = 1,
            BookingOrderItemDetailsId = 42,
            PassGuid = passGuid,
            PassStatus = PassStatus.Active
        };

        _passRepoMock.Setup(r => r.Table)
            .Returns(new List<QRCodePass> { pass }.AsQueryable());

        var tamperedPayload = $"{passGuid}:invalid_fake_signature";

        // Act
        var result = _qrScanService.ValidateScannedToken(tamperedPayload);

        // Assert
        Assert.That(result.IsValid, Is.False);
        Assert.That(result.Message, Contains.Substring("Tamper attempt detected"));
    }
}
