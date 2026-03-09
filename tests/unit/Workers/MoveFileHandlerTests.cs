using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using PortalJobSystem.Workers.Handlers;

namespace PortalJobSystem.Workers.UnitTests;

public sealed class MoveFileHandlerTests
{
    private readonly MoveFileHandler _sut = new(NullLogger<MoveFileHandler>.Instance);

    [Fact]
    public void JobType_ReturnsMove()
    {
        Assert.Equal("move", _sut.JobType);
    }

    [Fact]
    public async Task ExecuteAsync_ValidParameters_ReturnsSuccessWithDestinationPath()
    {
        var parameters = JsonSerializer.SerializeToElement(new
        {
            sourcePath = "/documents/report.pdf",
            destinationPath = "/archive/report.pdf"
        });

        var result = await _sut.ExecuteAsync(Guid.NewGuid(), parameters, CancellationToken.None);

        Assert.Equal("/archive/report.pdf", result.Data.GetProperty("destinationPath").GetString());
        Assert.Equal(0L, result.Data.GetProperty("bytesProcessed").GetInt64());
    }

    [Fact]
    public async Task ExecuteAsync_CancellationRequested_ThrowsOperationCanceledException()
    {
        var parameters = JsonSerializer.SerializeToElement(new
        {
            sourcePath = "/a",
            destinationPath = "/b"
        });
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => _sut.ExecuteAsync(Guid.NewGuid(), parameters, cts.Token));
    }
}
