using EInkDashboardDaemon.Aggregator;
using System.Runtime.Versioning;


namespace EInkDashboardDaemon
{
    [SupportedOSPlatform("windows")]
    internal static class Program
    {
        static async Task Main(string[] args)
        {
            DataAggregator dataAggregator = new();
            await dataAggregator.BeginMonitoring();

            while (true)
            {
                if (Console.KeyAvailable)
                {
                    var key = Console.ReadKey(intercept: true);
                    if (key.Key == ConsoleKey.Escape) break;
                }

                Console.WriteLine("Sending Data");
                await dataAggregator.SendDataToSerial();

                Console.WriteLine("Waiting for ACK");
                await dataAggregator.WaitForAck();
                Console.WriteLine("ACK received, waiting for 2s...");
                Thread.Sleep(2000);
            }
        }
    }
}