using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using PortalJobSystem.Workers.Handlers;

namespace PortalJobSystem.Workers.UnitTests;

public sealed class CreateFileHandlerTests
{
    private readonly CreateFileHandler _sut = new(NullLogger<CreateFileHandler>.Instance);

    [Fact]
    public void JobType_ReturnsCreate()
    {
        Assert.Equal("create", _sut.JobType);
    }

    [Fact]
    public async Task ExecuteAsync_ValidParameters_ReturnsSuccessWithPathAndBytesWritten()
    {
        var parameters = JsonSerializer.SerializeToElement(new
        {
            path = "/documents/notes.txt",
            content = "Hello, world!"
        });

        var result = await _sut.ExecuteAsync(Guid.NewGuid(), parameters, CancellationToken.None);

        Assert.Equal("/documents/notes.txt", result.Data.GetProperty("path").GetString());
        Assert.Equal(13L, result.Data.GetProperty("bytesWritten").GetInt64());
    }

    [Fact]
    public async Task ExecuteAsync_MissingContent_ReturnsZeroBytesWritten()
    {
        var parameters = JsonSerializer.SerializeToElement(new
        {
            path = "/documents/empty.txt"
        });

        var result = await _sut.ExecuteAsync(Guid.NewGuid(), parameters, CancellationToken.None);

        Assert.Equal("/documents/empty.txt", result.Data.GetProperty("path").GetString());
        Assert.Equal(0L, result.Data.GetProperty("bytesWritten").GetInt64());
    }

    [Fact]
    public async Task ExecuteAsync_CancellationRequested_ThrowsOperationCanceledException()
    {
        var parameters = JsonSerializer.SerializeToElement(new
        {
            path = "/a/b.txt",
            content = "data"
        });
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => _sut.ExecuteAsync(Guid.NewGuid(), parameters, cts.Token));
    }
}
