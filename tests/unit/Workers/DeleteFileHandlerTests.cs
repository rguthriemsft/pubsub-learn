using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using PortalJobSystem.Workers.Handlers;

namespace PortalJobSystem.Workers.UnitTests;

public sealed class DeleteFileHandlerTests
{
    private readonly DeleteFileHandler _sut = new(NullLogger<DeleteFileHandler>.Instance);

    [Fact]
    public void JobType_ReturnsDelete()
    {
        Assert.Equal("delete", _sut.JobType);
    }

    [Fact]
    public async Task ExecuteAsync_ValidParameters_ReturnsSuccessWithPath()
    {
        var parameters = JsonSerializer.SerializeToElement(new
        {
            path = "/documents/obsolete.pdf"
        });

        var result = await _sut.ExecuteAsync(Guid.NewGuid(), parameters, CancellationToken.None);

        Assert.Equal("/documents/obsolete.pdf", result.Data.GetProperty("path").GetString());
    }

    [Fact]
    public async Task ExecuteAsync_CancellationRequested_ThrowsOperationCanceledException()
    {
        var parameters = JsonSerializer.SerializeToElement(new
        {
            path = "/a.txt"
        });
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => _sut.ExecuteAsync(Guid.NewGuid(), parameters, cts.Token));
    }
}
