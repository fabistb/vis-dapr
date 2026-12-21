using AwesomeAssertions;
using Main.Controllers;
using Main.Models;
using Main.Services;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace Main.UnitTests.Controllers;

[TestClass]
public sealed class CryptographyControllerTests
{
    private readonly Mock<ICryptographyService> _service = new();
    private readonly CryptographyDto _dto = new() { SecretMessage = "secret" };

    [TestMethod]
    public async Task Encrypt_Message_ReturnsEncryptedMessage()
    {
        _service.Setup(s => s.Encrypt(_dto)).ReturnsAsync("enc");

        var result = await new CryptographyController(_service.Object).Encrypt(_dto);

        result.Should().BeOfType<OkObjectResult>().Which.Value.Should().Be("enc");
    }

    [TestMethod]
    public async Task Decrypt_Message_ReturnsDecryptedMessage()
    {
        _service.Setup(s => s.Decrypt(_dto)).ReturnsAsync("dec");

        var result = await new CryptographyController(_service.Object).Decrypt(_dto);

        result.Should().BeOfType<OkObjectResult>().Which.Value.Should().Be("dec");
    }
}
