using RepairShop.Domain.Common;
using RepairShop.Domain.Common.Enums;
using RepairShop.Domain.Common.Exceptions;
using RepairShop.Domain.Modules.Identity.Entities;
using RepairShop.Domain.Modules.Quotes.Enums;
using RepairShop.Domain.Modules.Tickets;

namespace RepairShop.Domain.Modules.Quotes;

public class Quote : BaseEntity
{
    public Guid RepairTicketId { get; private set; }
    public string Description { get; private set; } = default!;
    public decimal TotalAmount { get; private set; }
    public QuoteStatus Status { get; private set; } = QuoteStatus.Pending;
    public Guid CreatedByUserId { get; private set; }
    public int Version { get; private set; } = 1;
    public Guid? PreviousQuoteId { get; private set; }
    public string? RejectReason { get; private set; }
    public DateTime? RespondedAt { get; private set; }

    public RepairTicket RepairTicket { get; private set; } = default!;
    public User CreatedByUser { get; private set; } = default!;

    private readonly List<QuoteItem> _items = new();
    public IReadOnlyCollection<QuoteItem> Items => _items.AsReadOnly();

    private Quote() { } // for EF Core

    public Quote(Guid repairTicketId, string description, Guid createdByUserId,
        int version = 1, Guid? previousQuoteId = null)
    {
        if (string.IsNullOrWhiteSpace(description))
            throw new DomainException("Mô tả báo giá không được để trống.");

        RepairTicketId = repairTicketId;
        Description = description;
        CreatedByUserId = createdByUserId;
        Version = version;
        PreviousQuoteId = previousQuoteId;
    }

    public void AddItem(QuoteItemType itemType, string description, int quantity, decimal unitPrice,
        Guid? partId = null, Guid? serviceId = null)
    {
        if (Status != QuoteStatus.Pending)
            throw new DomainException("Không thể chỉnh sửa báo giá đã được khách phản hồi.");

        var item = new QuoteItem(Id, itemType, description, quantity, unitPrice, partId, serviceId);
        _items.Add(item);
        TotalAmount = _items.Sum(i => i.Subtotal);
    }

    public void Approve()
    {
        if (Status != QuoteStatus.Pending)
            throw new DomainException("Chỉ báo giá đang chờ (Pending) mới có thể được duyệt.");
        if (_items.Count == 0)
            throw new DomainException("Không thể duyệt báo giá chưa có hạng mục nào.");

        Status = QuoteStatus.Approved;
        RespondedAt = DateTime.UtcNow;
        MarkUpdated();
    }

    public void Reject(string reason)
    {
        if (Status != QuoteStatus.Pending)
            throw new DomainException("Chỉ báo giá đang chờ (Pending) mới có thể bị từ chối.");
        if (string.IsNullOrWhiteSpace(reason))
            throw new DomainException("Phải nêu lý do khi từ chối báo giá.");

        Status = QuoteStatus.QuoteRejected;
        RejectReason = reason;
        RespondedAt = DateTime.UtcNow;
        MarkUpdated();
    }

    public void MarkNeedsRequote()
    {
        if (Status != QuoteStatus.QuoteRejected)
            throw new DomainException("Chỉ báo giá đã bị từ chối mới có thể yêu cầu báo giá lại.");
        Status = QuoteStatus.NeedsRequote;
        MarkUpdated();
    }
}