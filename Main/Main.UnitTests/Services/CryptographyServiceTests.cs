using System.Text;
using AwesomeAssertions;
using Dapr.Client;
using Main.Models;
using Main.Services;
using Moq;

namespace Main.UnitTests.Services;

[TestClass]
public sealed class CryptographyServiceTests
{
    private readonly Mock<DaprClient> _dapr = new();

    [TestMethod]
    public async Task Encrypt_Message_ReturnsBase64OfEncryptedBytes()
    {
        _dapr.Setup(d => d.EncryptAsync(CryptographyService.ComponentName, It.IsAny<ReadOnlyMemory<byte>>(), CryptographyService.KeyName,
                It.IsAny<EncryptionOptions>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ReadOnlyMemory<byte>([1, 2, 3]));

        var result = await new CryptographyService(_dapr.Object).Encrypt(new CryptographyDto { SecretMessage = "x" });

        result.Should().Be(Convert.ToBase64String([1, 2, 3]));
    }

    [TestMethod]
    public async Task Decrypt_Base64Message_ReturnsDecryptedText()
    {
        _dapr.Setup(d => d.DecryptAsync(CryptographyService.ComponentName, It.IsAny<ReadOnlyMemory<byte>>(), CryptographyService.KeyName,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ReadOnlyMemory<byte>(Encoding.UTF8.GetBytes("plain")));

        var result = await new CryptographyService(_dapr.Object).Decrypt(new CryptographyDto { SecretMessage = Convert.ToBase64String([1, 2]) });

        result.Should().Be("plain");
    }
}
