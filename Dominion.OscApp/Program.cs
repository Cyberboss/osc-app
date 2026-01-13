using System;
using System.IO.Abstractions;
using System.Threading;
using System.Threading.Tasks;

using VRC.OSCQuery;

namespace Dominion.OscApp
{
    internal class Program
    {
        static async Task Main()
        {
            using var service = new OSCQueryServiceBuilder()
                .WithTcpPort(Extensions.GetAvailableTcpPort())
                .WithUdpPort(Extensions.GetAvailableUdpPort())
                .WithServiceName("Dominion.OscApp")
                .WithDefaults()
                .Build();

            using var recorder = new Recorder(new FileSystem(), new Uri("http://localhost:8080"));

            await recorder.StartAsync(CancellationToken.None);

            await Task.Delay(TimeSpan.FromSeconds(30));

            await recorder.StopAsync(CancellationToken.None);
        }
    }
}
