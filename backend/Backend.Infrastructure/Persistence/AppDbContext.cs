using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RepairShop.Application.Common.Events;
using RepairShop.Domain.Common;
using RepairShop.Domain.Common.Enums;
using RepairShop.Domain.Modules.Appointments;
using RepairShop.Domain.Modules.Billing;
using RepairShop.Domain.Modules.Catalog.Entities;
using RepairShop.Domain.Modules.Content.Entities;
using RepairShop.Domain.Modules.Customers.Entities;
using RepairShop.Domain.Modules.Devices.Entities;
using RepairShop.Domain.Modules.Diagnostics.Entities;
using RepairShop.Domain.Modules.Identity.Entities;
using RepairShop.Domain.Modules.Inspections;
using RepairShop.Domain.Modules.Inventory.Entities;
using RepairShop.Domain.Modules.Notifications.Entities;
using RepairShop.Domain.Modules.Quotes;
using RepairShop.Domain.Modules.Reviews;
using RepairShop.Domain.Modules.SLA;
using RepairShop.Domain.Modules.Tickets;
using RepairShop.Domain.Modules.Warranty;
using RepairShop.Infrastructure.Modules.Catalog.Persistence;
using RepairShop.Infrastructure.Modules.Content.Persistence;
using RepairShop.Infrastructure.Modules.Customers.Persistence;
using RepairShop.Infrastructure.Modules.Devices.Persistence;
using RepairShop.Infrastructure.Modules.Diagnostics.Persistence;
using RepairShop.Infrastructure.Modules.Identity.Persistence;
using RepairShop.Infrastructure.Modules.Inventory.Persistence;
using RepairShop.Infrastructure.Modules.Notifications.Persistence;

namespace RepairShop.Infrastructure.Persistence;

public class AppDbContext : DbContext, IContentDbContext, ICatalogDbContext, IDiagnosticsDbContext, IIdentityDbContext, INotificationsDbContext, IInventoryDbContext, ICustomersDbContext, IDevicesDbContext
{
    private readonly IPublisher? _publisher;
    private readonly IPostCommitEventBuffer? _postCommitEventBuffer;
    private readonly ILogger<AppDbContext>? _logger;

    public AppDbContext(
        DbContextOptions<AppDbContext> options,
        IPublisher? publisher = null,
        IPostCommitEventBuffer? postCommitEventBuffer = null,
        ILogger<AppDbContext>? logger = null) : base(options)
    {
        _publisher = publisher;
        _postCommitEventBuffer = postCommitEventBuffer;
        _logger = logger;
    }

    public DbSet<Role> Roles => Set<Role>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Brand> Brands => Set<Brand>();
    public DbSet<DeviceModel> DeviceModels => Set<DeviceModel>();
    public DbSet<Device> Devices => Set<Device>();
    public DbSet<RepairStatus> RepairStatuses => Set<RepairStatus>();
    public DbSet<RepairTicket> RepairTickets => Set<RepairTicket>();
    public DbSet<Quote> Quotes => Set<Quote>();
    public DbSet<Warranty> Warranties => Set<Warranty>();
    public DbSet<WarrantyPackage> WarrantyPackages => Set<WarrantyPackage>();
    public DbSet<RepairTicketStatusHistory> RepairTicketStatusHistories => Set<RepairTicketStatusHistory>();
    public DbSet<TicketImage> TicketImages => Set<TicketImage>();
    public DbSet<TicketPart> TicketParts => Set<TicketPart>();
    public DbSet<Part> Parts => Set<Part>();
    public DbSet<Inventory> Inventories => Set<Inventory>();
    public DbSet<QuoteItem> QuoteItems => Set<QuoteItem>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<InventoryTransaction> InventoryTransactions => Set<InventoryTransaction>();
    public DbSet<Service> Services => Set<Service>();
    public DbSet<Article> Articles => Set<Article>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<TimeSlotConfig> TimeSlotConfigs => Set<TimeSlotConfig>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<SLAPolicy> SLAPolicies => Set<SLAPolicy>();
    public DbSet<TicketSLA> TicketSLAs => Set<TicketSLA>();
    public DbSet<DiagnosisSymptom> DiagnosisSymptoms => Set<DiagnosisSymptom>();
    public DbSet<InspectionResult> InspectionResults => Set<InspectionResult>();
    public DbSet<InspectionItemResult> InspectionItemResults => Set<InspectionItemResult>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.UsePropertyAccessMode(PropertyAccessMode.Field);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        CrossModuleForeignKeyConfiguration.Configure(modelBuilder);
    }

    public Task AcquirePartLockAsync(Guid partId, CancellationToken cancellationToken = default)
    {
        var lockKey = $"inventory_part:{partId:N}";
        return Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock(hashtext({lockKey}))",
            cancellationToken);
    }

    public void TrackNewInventoryTransaction(InventoryTransaction transaction) =>
        Entry(transaction).State = EntityState.Added;

    public override async Task<int> SaveChangesAsync(
        CancellationToken cancellationToken = default)
    {
        await DispatchDomainEventsAsync(cancellationToken);
        await SynchronizeTicketSlaLifecycleAsync(cancellationToken);

        var result = await base.SaveChangesAsync(cancellationToken);

        // Chỉ flush Post-Commit Events khi không nằm trong transaction tường minh của UnitOfWork.
        // Nếu có transaction, UnitOfWork chịu trách nhiệm flush ngay sau CommitAsync().
        if (Database.CurrentTransaction is null)
        {
            await DispatchPostCommitEventsAsync(cancellationToken);
        }

        return result;
    }

    private async Task DispatchDomainEventsAsync(CancellationToken cancellationToken)
    {
        if (_publisher is null)
            return;

        // Vòng lặp tối đa phòng trường hợp event handler phát sinh thêm domain event mới.
        for (var iteration = 0; iteration < 5; iteration++)
        {
            var entitiesWithEvents = ChangeTracker.Entries<BaseEntity>()
                .Select(entry => entry.Entity)
                .Where(entity => entity.DomainEvents.Count > 0)
                .ToList();

            if (entitiesWithEvents.Count == 0)
                break;

            var domainEvents = entitiesWithEvents
                .SelectMany(entity => entity.DomainEvents)
                .ToList();

            foreach (var entity in entitiesWithEvents)
                entity.ClearDomainEvents();

            foreach (var domainEvent in domainEvents)
            {
                var notificationType = typeof(DomainEventNotification<>).MakeGenericType(domainEvent.GetType());
                var notification = (INotification)Activator.CreateInstance(notificationType, domainEvent)!;
                await _publisher.Publish(notification, cancellationToken);
            }
        }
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

    private async Task SynchronizeTicketSlaLifecycleAsync(CancellationToken cancellationToken)
    {
        var ticketEntries = ChangeTracker.Entries<RepairTicket>()
            .Where(entry => entry.State == EntityState.Added ||
                (entry.State == EntityState.Modified &&
                 entry.Property(ticket => ticket.StatusId).IsModified))
            .ToList();

        foreach (var entry in ticketEntries)
        {
            var ticket = entry.Entity;
            var statusCode = ticket.Status?.Code
                ?? await RepairStatuses.Where(status => status.Id == ticket.StatusId)
                    .Select(status => status.Code)
                    .SingleAsync(cancellationToken);
            var deviceType = ticket.Device?.DeviceType
                ?? await Devices.Where(device => device.Id == ticket.DeviceId)
                    .Select(device => device.DeviceType)
                    .SingleAsync(cancellationToken);

            if (entry.State == EntityState.Modified)
            {
                var activeSlas = await TicketSLAs
                    .Where(sla => sla.RepairTicketId == ticket.Id &&
                        sla.Status != SLAStatus.Completed)
                    .ToListAsync(cancellationToken);
                foreach (var activeSla in activeSlas)
                    activeSla.Complete(DateTime.UtcNow);
            }

            var policy = await SLAPolicies
                .Where(candidate => candidate.IsActive &&
                    candidate.StatusCode == statusCode &&
                    (candidate.DeviceType == deviceType || candidate.DeviceType == null))
                .OrderByDescending(candidate => candidate.DeviceType.HasValue)
                .FirstOrDefaultAsync(cancellationToken);

            if (policy is not null)
                TicketSLAs.Add(new TicketSLA(ticket.Id, policy.Id, statusCode,
                    entry.State == EntityState.Added ? ticket.ReceivedAt : DateTime.UtcNow,
                    policy.DurationMinutes));
        }
    }
}
