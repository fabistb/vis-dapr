using System.Text;
using AwesomeAssertions;
using Dapr.Client;
using Main.Models;
using Main.Services;
using Moq;

namespace Main.UnitTests.Services;

[TestClass]
public sealed class BlobStorageServiceTests
{
    private readonly Mock<DaprClient> _dapr = new();
    private BindingRequest? _request;

    private BlobStorageService CreateSut(string responseJson = "{}")
    {
        _dapr.Setup(d => d.InvokeBindingAsync(It.IsAny<BindingRequest>(), It.IsAny<CancellationToken>()))
            .Callback<BindingRequest, CancellationToken>((r, _) => _request = r)
            .ReturnsAsync(new BindingResponse(new BindingRequest("b", "o"), Encoding.UTF8.GetBytes(responseJson), new Dictionary<string, string>()));
        return new BlobStorageService(_dapr.Object);
    }

    [TestMethod]
    public async Task Create_Request_InvokesCreateAndReturnsBlobUrl()
    {
        var url = await CreateSut("""{"blobURL":"https://blob/a"}""").Create(new CreateBlobDto("a.json", new BlobData("x")));

        url.Should().Be("https://blob/a");
        _request!.BindingName.Should().Be(BlobStorageService.BindingName);
        _request.Operation.Should().Be("create");
        _request.Metadata["blobName"].Should().Be("a.json");
    }

    [TestMethod]
    public async Task Get_Name_InvokesGetWithMetadataFlag()
    {
        await CreateSut().Get("a.json", true);

        _request!.Operation.Should().Be("get");
        _request.Metadata["includeMetadata"].Should().Be("true");
    }

    [TestMethod]
    public async Task List_Request_InvokesList()
    {
        await CreateSut().List(new BlobStorageListDto(5, null, null, null));

        _request!.Operation.Should().Be("list");
    }

    [TestMethod]
    public async Task Delete_Name_InvokesDelete()
    {
        await CreateSut().Delete("a.json");

        _request!.Operation.Should().Be("delete");
        _request.Metadata["blobName"].Should().Be("a.json");
    }
}
