using AwesomeAssertions;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Second.Controllers;
using Second.Models;
using Second.Services;

namespace Second.UnitTests.Controllers;

[TestClass]
public sealed class StateStoreControllerTests
{
    [TestMethod]
    public async Task GetSharedStateStore_StateExists_ReturnsOkWithState()
    {
        var dto = new StateStoreDto("Ada", "Lovelace", 36);
        var service = new Mock<IStateStoreService>();
        service.Setup(s => s.GetSharedState()).ReturnsAsync(dto);

        var result = await new StateStoreController(service.Object).GetSharedStateStore();

        result.Should().BeOfType<OkObjectResult>().Which.Value.Should().Be(dto);
    }
}
