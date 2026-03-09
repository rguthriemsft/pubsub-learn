using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using PortalJobSystem.Workers.Handlers;
using PortalJobSystem.Workers.Pipeline;

namespace PortalJobSystem.Workers.UnitTests;

public sealed class OperationDispatcherTests
{
    [Theory]
    [InlineData("move")]
    [InlineData("create")]
    [InlineData("upload")]
    [InlineData("delete")]
    public void GetHandler_RegisteredJobType_ReturnsCorrectHandler(string jobType)
    {
        var handler = Substitute.For<IFileOperationHandler>();
        handler.JobType.Returns(jobType);

        var sut = new OperationDispatcher([handler]);

        var result = sut.GetHandler(jobType);

        Assert.Same(handler, result);
    }

    [Fact]
    public void GetHandler_UnknownJobType_ReturnsNull()
    {
        var handler = Substitute.For<IFileOperationHandler>();
        handler.JobType.Returns("move");

        var sut = new OperationDispatcher([handler]);

        Assert.Null(sut.GetHandler("rename"));
    }

    [Fact]
    public void GetHandler_IsCaseInsensitive()
    {
        var handler = Substitute.For<IFileOperationHandler>();
        handler.JobType.Returns("move");

        var sut = new OperationDispatcher([handler]);

        Assert.Same(handler, sut.GetHandler("MOVE"));
        Assert.Same(handler, sut.GetHandler("Move"));
    }

    [Fact]
    public void Constructor_DuplicateJobType_Throws()
    {
        var handler1 = Substitute.For<IFileOperationHandler>();
        handler1.JobType.Returns("move");

        var handler2 = Substitute.For<IFileOperationHandler>();
        handler2.JobType.Returns("move");

        Assert.Throws<ArgumentException>(() => new OperationDispatcher([handler1, handler2]));
    }

    [Fact]
    public void Constructor_NullHandlers_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new OperationDispatcher(null!));
    }

    [Fact]
    public void GetHandler_Null_ThrowsArgumentNullException()
    {
        var handler = Substitute.For<IFileOperationHandler>();
        handler.JobType.Returns("move");

        var sut = new OperationDispatcher([handler]);

        Assert.Throws<ArgumentNullException>(() => sut.GetHandler(null!));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void GetHandler_EmptyOrWhitespace_ThrowsArgumentException(string jobType)
    {
        var handler = Substitute.For<IFileOperationHandler>();
        handler.JobType.Returns("move");

        var sut = new OperationDispatcher([handler]);

        Assert.Throws<ArgumentException>(() => sut.GetHandler(jobType));
    }
}
