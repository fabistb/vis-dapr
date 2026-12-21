using AwesomeAssertions;
using Main.Controllers;
using Main.Models;
using Main.Services;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace Main.UnitTests.Controllers;

[TestClass]
public sealed class JobsControllerTests
{
    private readonly Mock<IJobsService> _service = new();

    [TestMethod]
    public async Task ScheduleJob_Job_SchedulesAndReturnsOk()
    {
        var job = new JobsDto { JobName = "j" };

        var result = await new JobsController(_service.Object).ScheduleJob(job);

        result.Should().BeOfType<OkResult>();
        _service.Verify(s => s.ScheduleJob(job), Times.Once);
    }

    [TestMethod]
    public async Task GetJob_Name_ReturnsJob()
    {
        var job = new object();
        _service.Setup(s => s.GetJob("j")).ReturnsAsync(job);

        var result = await new JobsController(_service.Object).GetJob("j");

        result.Should().BeOfType<OkObjectResult>().Which.Value.Should().BeSameAs(job);
    }

    [TestMethod]
    public async Task DeleteJob_Name_DeletesAndReturnsOk()
    {
        var result = await new JobsController(_service.Object).DeleteJob("j");

        result.Should().BeOfType<OkResult>();
        _service.Verify(s => s.DeleteJob("j"), Times.Once);
    }
}
