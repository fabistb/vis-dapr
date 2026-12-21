using GrpcDaprClient = Dapr.Client.Autogen.Grpc.v1.Dapr.DaprClient;
using Dapr.Jobs;
using Dapr.Jobs.Models;
using Dapr.Jobs.Models.Responses;
using Main.Models;
using Main.Services;
using Moq;

namespace Main.UnitTests.Services;

[TestClass]
public sealed class JobsServiceTests
{
    private readonly Mock<DaprJobsClient> _jobs = new Mock<DaprJobsClient>(Mock.Of<GrpcDaprClient>(), new HttpClient(), (string?)null);

    [TestMethod]
    public async Task ScheduleJob_Job_SchedulesRepeatingJob()
    {
        await new JobsService(_jobs.Object).ScheduleJob(new JobsDto { JobName = "j" });

        _jobs.Verify(j => j.ScheduleJobAsync("j", It.IsAny<DaprJobSchedule>(), null, null, 1000, null, It.IsAny<bool>(), It.IsAny<IJobFailurePolicyOptions>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task DeleteJob_Name_DeletesJob()
    {
        await new JobsService(_jobs.Object).DeleteJob("j");

        _jobs.Verify(j => j.DeleteJobAsync("j", It.IsAny<CancellationToken>()), Times.Once);
    }
}
