using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using PortalJobSystem.Workers.Handlers;

namespace PortalJobSystem.Workers.UnitTests;

public sealed class UploadFileHandlerTests
{
    private readonly UploadFileHandler _sut = new(NullLogger<UploadFileHandler>.Instance);

    [Fact]
    public void JobType_ReturnsUpload()
    {
        Assert.Equal("upload", _sut.JobType);
    }

    [Fact]
    public async Task ExecuteAsync_ValidParameters_ReturnsSuccessWithDestinationPath()
    {
        var parameters = JsonSerializer.SerializeToElement(new
        {
            destinationPath = "/uploads/image.png",
            blobReference = "staging/abc123/image.png"
        });

        var result = await _sut.ExecuteAsync(Guid.NewGuid(), parameters, CancellationToken.None);

        Assert.Equal("/uploads/image.png", result.Data.GetProperty("destinationPath").GetString());
        Assert.Equal(0L, result.Data.GetProperty("bytesUploaded").GetInt64());
    }

    [Fact]
    public async Task ExecuteAsync_CancellationRequested_ThrowsOperationCanceledException()
    {
        var parameters = JsonSerializer.SerializeToElement(new
        {
            destinationPath = "/a",
            blobReference = "staging/ref"
        });
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => _sut.ExecuteAsync(Guid.NewGuid(), parameters, cts.Token));
    }
}
