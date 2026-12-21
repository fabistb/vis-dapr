using AwesomeAssertions;
using Main.Controllers;
using Main.Models;
using Main.Services;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace Main.UnitTests.Controllers;

[TestClass]
public sealed class StateStoreControllerTests
{
    private readonly Mock<IStateStoreService> _service = new();
    private readonly StateStoreController _sut;
    private readonly StateStoreDto _dto = new("Ada", "Lovelace", 36);

    public StateStoreControllerTests() => _sut = new StateStoreController(_service.Object);

    [TestMethod]
    public async Task GetState_Always_ReturnsState()
    {
        _service.Setup(s => s.Get()).ReturnsAsync(_dto);

        (await _sut.GetState()).Should().BeOfType<OkObjectResult>().Which.Value.Should().Be(_dto);
    }

    [TestMethod]
    public async Task GetStateEtag_Always_ReturnsETagAndValue()
    {
        _service.Setup(s => s.GetEtag()).ReturnsAsync((_dto, "1"));

        var result = await _sut.GetStateEtag();

        result.Should().BeOfType<OkObjectResult>().Which.Value.Should().BeEquivalentTo(new { eTag = "1", value = _dto });
    }

    [TestMethod]
    public async Task DeleteState_Always_DeletesAndReturnsOk()
    {
        (await _sut.DeleteState()).Should().BeOfType<OkResult>();
        _service.Verify(s => s.Delete(), Times.Once);
    }

    [TestMethod]
    public async Task SetState_State_SetsAndReturnsOk()
    {
        (await _sut.SetState(_dto)).Should().BeOfType<OkResult>();
        _service.Verify(s => s.Set(_dto), Times.Once);
    }

    [TestMethod]
    public async Task UpdateState_ETagMatches_ReturnsOk()
    {
        var request = new StateStoreEtagDto("1", _dto);
        _service.Setup(s => s.Update(request)).ReturnsAsync(true);

        (await _sut.UpdateState(request)).Should().BeOfType<OkResult>();
    }

    [TestMethod]
    public async Task UpdateState_ETagMismatch_ReturnsBadRequest()
    {
        var request = new StateStoreEtagDto("1", _dto);
        _service.Setup(s => s.Update(request)).ReturnsAsync(false);

        (await _sut.UpdateState(request)).Should().BeOfType<BadRequestObjectResult>().Which.Value.Should().Be("eTag mismatch");
    }

    [TestMethod]
    public async Task SetSharedState_State_SetsSharedStateAndReturnsOk()
    {
        (await _sut.SetSharedState(_dto)).Should().BeOfType<OkResult>();
        _service.Verify(s => s.SetSharedState(_dto), Times.Once);
    }
}
