using System;
using System.IO.Abstractions;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.Extensions.Hosting;

using NAudio.Wave;

public class Recorder : IHostedService, IDisposable
{
    const string TargetDeviceName = "JOUNIVO";

    readonly IFileSystem fileSystem;
    readonly WaveInEvent sourceStream;
    readonly HttpClient httpClient;

    Task currentProcessingTask;
    WaveFileWriter? waveWriter;
    DateTimeOffset recordingStartTime;

    public Recorder(IFileSystem fileSystem, Uri mlServer)
    {
        WaveInCapabilities? capabilities = null;
        int i = 0;
        for (; i < WaveInEvent.DeviceCount; ++i)
        {
            capabilities = WaveInEvent.GetCapabilities(i);
            if (capabilities.Value.ProductName.Contains(TargetDeviceName))
                break;
        }

        if (!capabilities.HasValue)
            throw new InvalidOperationException($"Unable to find target device: {TargetDeviceName}");

        this.fileSystem = fileSystem ?? throw new ArgumentNullException(nameof(fileSystem));
        httpClient = new HttpClient();
        sourceStream = new WaveInEvent
        {
            DeviceNumber = i,
            WaveFormat = new WaveFormat(44100, capabilities.Value.Channels),
        };

        sourceStream.DataAvailable += this.SourceStreamDataAvailable;

        currentProcessingTask = Task.CompletedTask;
    }

    public void Dispose()
    {
        httpClient.Dispose();
        sourceStream.Dispose();
    }

    void SourceStreamDataAvailable(object? sender, WaveInEventArgs e)
    {
        if (waveWriter == null)
        {
            waveWriter = new WaveFileWriter(
                fileSystem.Path.Combine(
                    fileSystem.Path.GetTempPath(),
                    fileSystem.Path.GetRandomFileName()),
                sourceStream.WaveFormat);
            recordingStartTime = DateTimeOffset.UtcNow;
        }

        waveWriter.Write(e.Buffer, 0, e.BytesRecorded);

        if (DateTimeOffset.UtcNow >= recordingStartTime.AddSeconds(5) && currentProcessingTask.IsCompleted)
        {
            var currentWriter = waveWriter;
            waveWriter = null;
            currentProcessingTask = ProcessWav(currentWriter);
        }
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        sourceStream.StartRecording();
        return Task.CompletedTask;
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        sourceStream.StopRecording();
        var path = await CleanupWriter(waveWriter);
        if (path != null)
            fileSystem.File.Delete(path);

        await currentProcessingTask;
    }

    async Task ProcessWav(WaveFileWriter waveFileWriter)
    {
        var path = await CleanupWriter(waveFileWriter);
        if (path == null)
            return;

        try
        {

        }
        finally
        {
            fileSystem.File.Delete(path);
        }
    }

    async ValueTask<string?> CleanupWriter(WaveFileWriter? waveWriter)
    {
        if (waveWriter == null)
            return null;

        var path = waveWriter.Filename;
        await waveWriter.DisposeAsync();

        return path;
    }
}
