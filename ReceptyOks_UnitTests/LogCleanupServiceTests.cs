using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using Moq;
using ReceptyOks.Data;
using ReceptyOks.Services;
using ReceptyOks.Shared.Configuration;

namespace ReceptyOks_UnitTests;

[TestFixture]
public class LogCleanupServiceTests
{
    private static readonly TimeSpan StartupDelay = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan Interval = TimeSpan.FromHours(1);

    // Safety net only: tests advance the fake clock and wait for a signal, never for real time.
    private static readonly TimeSpan SignalTimeout = TimeSpan.FromSeconds(10);

    private Mock<ILocalDatabase> _db = null!;
    private Mock<ILogger<LogCleanupService>> _logger = null!;
    private TimerTrackingTimeProvider _time = null!;
    private SemaphoreSlim _cleanupCalls = null!;

    [SetUp]
    public void SetUp()
    {
        _db = new Mock<ILocalDatabase>();
        _logger = new Mock<ILogger<LogCleanupService>>();
        _time = new TimerTrackingTimeProvider();
        _cleanupCalls = new SemaphoreSlim(0);
    }

    [TearDown]
    public void TearDown()
    {
        _cleanupCalls.Dispose();
        _time.Dispose();
    }

    // ExecuteAsync runs in the background, so wait until it has created the periodic timer
    // and the startup-delay timer; advancing the clock before that would be lost.
    private async Task StartAsync(LogCleanupService service)
    {
        await service.StartAsync(CancellationToken.None);
        for (var i = 0; i < 2; i++)
        {
            Assert.That(await _time.TimersCreated.WaitAsync(SignalTimeout), Is.True, "timer was not created");
        }
    }

    private LogCleanupService CreateService() => new(
        _db.Object,
        new CleanupOptions
        {
            StartupDelay = StartupDelay,
            Interval = Interval,
            MaxAge = TimeSpan.FromDays(3)
        },
        _logger.Object,
        _time);

    private Task WaitForCleanupAsync() => _cleanupCalls.WaitAsync(SignalTimeout).ContinueWith(
        t => Assert.That(t.Result, Is.True, "cleanup was not invoked"), TaskScheduler.Default);

    [Test]
    public async Task ExecuteAsync_StartupDelayElapsed_RunsCleanupWithConfiguredMaxAgeDays()
    {
        _db.Setup(d => d.ClearOldLogsAsync(It.IsAny<int>())).ReturnsAsync(0).Callback(() => _cleanupCalls.Release());
        var service = CreateService();

        await StartAsync(service);
        _time.Advance(StartupDelay - TimeSpan.FromSeconds(1));
        _db.Verify(d => d.ClearOldLogsAsync(It.IsAny<int>()), Times.Never);

        _time.Advance(TimeSpan.FromSeconds(1));
        await WaitForCleanupAsync();
        await service.StopAsync(CancellationToken.None);

        _db.Verify(d => d.ClearOldLogsAsync(3), Times.Once);
    }

    [Test]
    public async Task ExecuteAsync_IntervalElapsed_RunsCleanupAgain()
    {
        _db.Setup(d => d.ClearOldLogsAsync(It.IsAny<int>())).ReturnsAsync(0).Callback(() => _cleanupCalls.Release());
        var service = CreateService();

        await StartAsync(service);
        _time.Advance(StartupDelay);
        await WaitForCleanupAsync();

        _time.Advance(Interval - StartupDelay);
        await WaitForCleanupAsync();

        _time.Advance(Interval);
        await WaitForCleanupAsync();
        await service.StopAsync(CancellationToken.None);

        _db.Verify(d => d.ClearOldLogsAsync(3), Times.Exactly(3));
    }

    [Test]
    public async Task ExecuteAsync_DatabaseFailure_IsLoggedAndServiceKeepsRunning()
    {
        _db.Setup(d => d.ClearOldLogsAsync(It.IsAny<int>()))
            .Callback(() => _cleanupCalls.Release())
            .ThrowsAsync(new InvalidOperationException("boom"));
        var service = CreateService();

        await StartAsync(service);
        _time.Advance(StartupDelay);
        await WaitForCleanupAsync();

        _time.Advance(Interval - StartupDelay);
        await WaitForCleanupAsync();
        await service.StopAsync(CancellationToken.None);

        _db.Verify(d => d.ClearOldLogsAsync(It.IsAny<int>()), Times.Exactly(2));
        _logger.Verify(l => l.Log(
            LogLevel.Error,
            It.IsAny<EventId>(),
            It.IsAny<It.IsAnyType>(),
            It.IsAny<InvalidOperationException>(),
            It.IsAny<Func<It.IsAnyType, Exception?, string>>()), Times.AtLeastOnce);
    }

    [Test]
    public async Task StopAsync_BeforeStartupDelay_DoesNotCleanup()
    {
        var service = CreateService();

        await StartAsync(service);
        _time.Advance(StartupDelay - TimeSpan.FromSeconds(1));
        await service.StopAsync(CancellationToken.None);
        _time.Advance(Interval);

        _db.Verify(d => d.ClearOldLogsAsync(It.IsAny<int>()), Times.Never);
    }

    private sealed class TimerTrackingTimeProvider : FakeTimeProvider, IDisposable
    {
        public SemaphoreSlim TimersCreated { get; } = new(0);

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            var timer = base.CreateTimer(callback, state, dueTime, period);
            TimersCreated.Release();
            return timer;
        }

        public void Dispose() => TimersCreated.Dispose();
    }
}
