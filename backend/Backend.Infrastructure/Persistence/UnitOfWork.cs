using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;
using RepairShop.Application.Common.Events;
using RepairShop.Application.Common.Interfaces;

namespace RepairShop.Infrastructure.Persistence;

internal sealed class UnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _context;
    private readonly IPublisher? _publisher;
    private readonly IPostCommitEventBuffer? _postCommitEventBuffer;
    private readonly ILogger<UnitOfWork>? _logger;

    public UnitOfWork(
        AppDbContext context,
        IPublisher? publisher = null,
        IPostCommitEventBuffer? postCommitEventBuffer = null,
        ILogger<UnitOfWork>? logger = null)
    {
        _context = context;
        _publisher = publisher;
        _postCommitEventBuffer = postCommitEventBuffer;
        _logger = logger;
    }

    /// <summary>
    /// Dùng ExecutionStrategy (không tự BeginTransaction tay) vì Npgsql provider có retry logic
    /// riêng cho lỗi tạm thời (transient failure). Các sự kiện Post-Commit chỉ được phát SAU KHI
    /// transaction đã CommitAsync thành công.
    /// </summary>
    public async Task ExecuteInTransactionAsync(Func<Task> operation, CancellationToken cancellationToken = default)
    {
        var strategy = _context.Database.CreateExecutionStrategy();

        await strategy.ExecuteAsync(async () =>
        {
            await using IDbContextTransaction transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

            try
            {
                await operation();
                await transaction.CommitAsync(cancellationToken);
            }
            catch
            {
                _postCommitEventBuffer?.Clear();
                await transaction.RollbackAsync(cancellationToken);
                throw;
            }
        });

        await DispatchPostCommitEventsAsync(cancellationToken);
    }

    private async Task DispatchPostCommitEventsAsync(CancellationToken cancellationToken)
    {
        if (_publisher is null || _postCommitEventBuffer is null)
            return;

        var events = _postCommitEventBuffer.Drain();
        foreach (var integrationEvent in events)
        {
            try
            {
                await _publisher.Publish(integrationEvent, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Lỗi khi phát sự kiện Post-Commit {EventType}.",
                    integrationEvent.GetType().Name);
            }
        }
    }
}