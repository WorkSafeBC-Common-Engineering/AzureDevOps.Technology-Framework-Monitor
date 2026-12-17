using System.Diagnostics;
using Microsoft.Extensions.Logging;
using Moq;
using TfmScanWithToken;

namespace PythonVersionUnitTests
{
    public class HeartbeatTests
    {
        [Fact]
        public async Task RunHeartbeat_LogsPingEveryMinuteUntilCancelled()
        {
            var logger = new Mock<ILogger>();
            var firstPing = new TaskCompletionSource<TimeSpan>(TaskCreationOptions.RunContinuationsAsynchronously);
            var secondPing = new TaskCompletionSource<TimeSpan>(TaskCreationOptions.RunContinuationsAsynchronously);
            var elapsed = Stopwatch.StartNew();
            var pingCount = 0;
            logger.Setup(value => value.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((state, type) => state.ToString() == "ping"),
                It.IsAny<Exception?>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()))
                .Callback(new InvocationAction(_ =>
                {
                    var timestamp = elapsed.Elapsed;
                    if (Interlocked.Increment(ref pingCount) == 1)
                    {
                        firstPing.TrySetResult(timestamp);
                    }
                    else
                    {
                        secondPing.TrySetResult(timestamp);
                    }
                }));
            using var cancellation = new CancellationTokenSource();
            var thread = new Thread(() => Program.RunHeartbeat(logger.Object, cancellation.Token))
            {
                IsBackground = true
            };
            thread.Start();

            try
            {
                var firstTimestamp = await firstPing.Task.WaitAsync(TimeSpan.FromSeconds(75));
                var secondTimestamp = await secondPing.Task.WaitAsync(TimeSpan.FromSeconds(75));

                Assert.True(firstTimestamp >= TimeSpan.FromMinutes(1));
                Assert.True(secondTimestamp - firstTimestamp >= TimeSpan.FromMinutes(1));
            }
            finally
            {
                cancellation.Cancel();
                Assert.True(thread.Join(TimeSpan.FromSeconds(5)), "Heartbeat did not stop promptly after cancellation.");
            }

            Assert.Equal(2, pingCount);
            logger.Verify(value => value.Log(
                LogLevel.Information,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((state, type) => state.ToString() == "ping"),
                null,
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()), Times.Exactly(2));
            logger.VerifyNoOtherCalls();
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void RunHeartbeat_CancellationStopsWithoutWaitingForNextPing(bool cancelBeforeStarting)
        {
            var logger = new Mock<ILogger>();
            using var cancellation = new CancellationTokenSource();
            if (cancelBeforeStarting)
            {
                cancellation.Cancel();
            }

            var thread = new Thread(() => Program.RunHeartbeat(logger.Object, cancellation.Token))
            {
                IsBackground = true
            };
            thread.Start();
            cancellation.Cancel();

            Assert.True(thread.Join(TimeSpan.FromSeconds(5)), "Heartbeat did not stop promptly after cancellation.");
            logger.VerifyNoOtherCalls();
        }
    }
}
