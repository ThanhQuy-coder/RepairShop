using RepairShop.Application.Modules.Notifications.Contracts;
using System.Reflection;
using Microsoft.Extensions.Logging;
using Moq;
using RepairShop.Application.Common.Exceptions;
using RepairShop.Application.Common.Interfaces;
using RepairShop.Application.Modules.Quotes.Commands;
using RepairShop.Application.Modules.Quotes.Validators;
using RepairShop.Application.Modules.Tickets.Queries;
using RepairShop.Domain.Common;
using RepairShop.Domain.Common.Enums;
using RepairShop.Domain.Common.Exceptions;
using RepairShop.Domain.Modules.Customers.Entities;
using RepairShop.Domain.Modules.Devices.Entities;
using RepairShop.Domain.Modules.Quotes;
using RepairShop.Domain.Modules.Quotes.Enums;
using RepairShop.Domain.Modules.Tickets;

namespace RepairShop.UnitTests.Application.Quotes;

public class PublicQuoteActionsTests
{
    private static RepairStatus Status(int id, string code, string? name = null) =>
        new(id, code, name ?? code, id);

    private static void SetProperty<T>(object target, string propertyName, T value)
    {
        var prop = target.GetType().GetProperty(
            propertyName,
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        Assert.NotNull(prop);
        prop!.SetValue(target, value);
    }

    private static (RepairTicket Ticket, Quote LatestQuote) CreateTicketWaitingApproval(
        string ticketCode = "RT-20261122-1234",
        string customerPhone = "0901234567",
        Guid? customerUserId = null,
        Guid? technicianId = null,
        bool includePreviousRejectedQuote = false,
        bool attachQuote = true)
    {
        var receptionistId = Guid.NewGuid();
        var techId = technicianId ?? Guid.NewGuid();
        var customer = new Customer("Khách Hàng Test", customerPhone, userId: customerUserId);
        var device = new Device(customer.Id, DeviceType.Phone, "iPhone", "13");

        var ticket = new RepairTicket(
            ticketCode,
            customer.Id,
            device.Id,
            receptionistId,
            "Pin tụt nhanh",
            Status(1, RepairStatusCodes.CheckedIn, "Đã tiếp nhận"));

        SetProperty(ticket, nameof(RepairTicket.Customer), customer);
        SetProperty(ticket, nameof(RepairTicket.Device), device);

        ticket.AssignTechnician(techId, Status(2, RepairStatusCodes.Assigned), receptionistId);
        ticket.StartDiagnosis(Status(3, RepairStatusCodes.Diagnosing), techId);
        ticket.SubmitDiagnosis("Pin chai", "Lão hóa pin", "Thay pin mới", null);

        Quote latestQuote = null!;
        if (attachQuote)
        {
            if (includePreviousRejectedQuote)
            {
                var v1 = new Quote(ticket.Id, "Báo giá lần 1", receptionistId, version: 1);
                v1.AddItem(QuoteItemType.Service, "Thay pin", 1, 500000m, serviceId: Guid.NewGuid());
                v1.Reject("Giá cao");
                v1.MarkNeedsRequote();
                ticket.AttachQuote(v1);
                ticket.SubmitQuote(Status(4, RepairStatusCodes.WaitingApproval), receptionistId);

                var v2 = new Quote(ticket.Id, "Báo giá lần 2", receptionistId, version: 2, previousQuoteId: v1.Id);
                v2.AddItem(QuoteItemType.Service, "Thay pin chuẩn", 1, 350000m, serviceId: Guid.NewGuid());
                ticket.AttachQuote(v2);
                latestQuote = v2;
            }
            else
            {
                var quote = new Quote(ticket.Id, "Báo giá thay pin", receptionistId, version: 1);
                quote.AddItem(QuoteItemType.Service, "Thay pin iPhone 13", 1, 400000m, serviceId: Guid.NewGuid());
                ticket.AttachQuote(quote);
                ticket.SubmitQuote(Status(4, RepairStatusCodes.WaitingApproval), receptionistId);
                latestQuote = quote;
            }
        }

        return (ticket, latestQuote);
    }

    private static Mock<IUnitOfWork> CreateImmediateUnitOfWorkMock()
    {
        var uow = new Mock<IUnitOfWork>();
        uow.Setup(u => u.ExecuteInTransactionAsync(It.IsAny<Func<Task>>(), It.IsAny<CancellationToken>()))
            .Returns<Func<Task>, CancellationToken>((op, _) => op());
        return uow;
    }

    [Fact]
    public async Task TrackTicketByCode_WhenQuotesExist_ReturnsLatestQuoteVersionWithItems()
    {
        var (ticket, latestQuote) = CreateTicketWaitingApproval(includePreviousRejectedQuote: true);
        var ticketRepo = new Mock<IRepairTicketRepository>();
        ticketRepo.Setup(r => r.GetByTicketCodeForTrackingAsync(ticket.TicketCode)).ReturnsAsync(ticket);

        var handler = new TrackTicketByCodeQueryHandler(ticketRepo.Object);
        var result = await handler.Handle(new TrackTicketByCodeQuery(ticket.TicketCode), CancellationToken.None);

        Assert.NotNull(result.LatestQuote);
        Assert.Equal(latestQuote.Id, result.LatestQuote!.Id);
        Assert.Equal(2, result.LatestQuote.Version);
        Assert.Equal("Pending", result.LatestQuote.Status);
        Assert.Equal(350000m, result.LatestQuote.TotalAmount);
        Assert.Single(result.LatestQuote.Items);
        Assert.Equal("Thay pin chuẩn", result.LatestQuote.Items[0].Description);
    }

    [Fact]
    public async Task TrackTicketByCode_WhenNoQuotesExist_ReturnsNullLatestQuote()
    {
        var (ticket, _) = CreateTicketWaitingApproval(attachQuote: false);
        var ticketRepo = new Mock<IRepairTicketRepository>();
        ticketRepo.Setup(r => r.GetByTicketCodeForTrackingAsync(ticket.TicketCode)).ReturnsAsync(ticket);

        var handler = new TrackTicketByCodeQueryHandler(ticketRepo.Object);
        var result = await handler.Handle(new TrackTicketByCodeQuery(ticket.TicketCode), CancellationToken.None);

        Assert.Null(result.LatestQuote);
    }

    [Fact]
    public async Task PublicApproveQuote_WalkInGuestWithMatchingFormattedPhone_ApprovesQuoteMovesToInRepairAndNotifiesTech()
    {
        var techId = Guid.NewGuid();
        var (ticket, quote) = CreateTicketWaitingApproval(
            customerPhone: "0901234567",
            customerUserId: null,
            technicianId: techId);

        var ticketRepo = new Mock<IRepairTicketRepository>();
        ticketRepo.Setup(r => r.GetByTicketCodeForQuoteActionAsync(ticket.TicketCode)).ReturnsAsync(ticket);

        var statusRepo = new Mock<IRepairStatusRepository>();
        statusRepo.Setup(r => r.GetByCodeAsync(RepairStatusCodes.InRepair))
            .ReturnsAsync(Status(5, RepairStatusCodes.InRepair, "Đang sửa chữa"));

        var currentUser = new Mock<ICurrentUserService>();
        currentUser.SetupGet(c => c.UserId).Returns((Guid?)null);

        var uow = CreateImmediateUnitOfWorkMock();
        var notification = new Mock<INotificationService>();
        var logger = new Mock<ILogger<PublicApproveQuoteCommandHandler>>();

        var handler = new PublicApproveQuoteCommandHandler(
            ticketRepo.Object,
            statusRepo.Object,
            currentUser.Object,
            uow.Object,
            notification.Object,
            logger.Object);

        var result = await handler.Handle(
            new PublicApproveQuoteCommand(ticket.TicketCode, quote.Id, "0901 234 567"),
            CancellationToken.None);

        Assert.Equal("Approved", result.Status);
        Assert.Equal(QuoteStatus.Approved, quote.Status);
        Assert.Equal(RepairStatusCodes.InRepair, ticket.Status.Code);
        Assert.Equal(ticket.ReceptionistId, ticket.StatusHistories.Last().ChangedByUserId);
        ticketRepo.Verify(r => r.TrackNewStatusHistory(It.IsAny<RepairTicketStatusHistory>()), Times.Once);
        ticketRepo.Verify(r => r.SaveChangesAsync(), Times.Once);
        notification.Verify(
            n => n.CreateAsync(
                techId,
                NotificationTypes.QuoteApproved,
                It.IsAny<string>(),
                It.IsAny<string>(),
                "Ticket",
                ticket.Id),
            Times.Once);
    }

    [Fact]
    public async Task PublicApproveQuote_WalkInGuestWithWrongPhone_ThrowsForbiddenException()
    {
        var (ticket, quote) = CreateTicketWaitingApproval(customerPhone: "0901234567", customerUserId: null);

        var ticketRepo = new Mock<IRepairTicketRepository>();
        ticketRepo.Setup(r => r.GetByTicketCodeForQuoteActionAsync(ticket.TicketCode)).ReturnsAsync(ticket);

        var currentUser = new Mock<ICurrentUserService>();
        currentUser.SetupGet(c => c.UserId).Returns((Guid?)null);

        var handler = new PublicApproveQuoteCommandHandler(
            ticketRepo.Object,
            new Mock<IRepairStatusRepository>().Object,
            currentUser.Object,
            CreateImmediateUnitOfWorkMock().Object,
            new Mock<INotificationService>().Object,
            new Mock<ILogger<PublicApproveQuoteCommandHandler>>().Object);

        await Assert.ThrowsAsync<ForbiddenException>(() => handler.Handle(
            new PublicApproveQuoteCommand(ticket.TicketCode, quote.Id, "0999888777"),
            CancellationToken.None));
    }

    [Fact]
    public async Task PublicApproveQuote_GuestMissingPhone_ThrowsForbiddenException()
    {
        var (ticket, quote) = CreateTicketWaitingApproval(customerPhone: "0901234567", customerUserId: null);

        var ticketRepo = new Mock<IRepairTicketRepository>();
        ticketRepo.Setup(r => r.GetByTicketCodeForQuoteActionAsync(ticket.TicketCode)).ReturnsAsync(ticket);

        var currentUser = new Mock<ICurrentUserService>();
        currentUser.SetupGet(c => c.UserId).Returns((Guid?)null);

        var handler = new PublicApproveQuoteCommandHandler(
            ticketRepo.Object,
            new Mock<IRepairStatusRepository>().Object,
            currentUser.Object,
            CreateImmediateUnitOfWorkMock().Object,
            new Mock<INotificationService>().Object,
            new Mock<ILogger<PublicApproveQuoteCommandHandler>>().Object);

        await Assert.ThrowsAsync<ForbiddenException>(() => handler.Handle(
            new PublicApproveQuoteCommand(ticket.TicketCode, quote.Id, null),
            CancellationToken.None));
    }

    [Fact]
    public async Task PublicApproveQuote_LoggedInOwningCustomerWithoutPhone_SucceedsAndUsesCustomerUserId()
    {
        var customerUserId = Guid.NewGuid();
        var (ticket, quote) = CreateTicketWaitingApproval(
            customerPhone: "0901234567",
            customerUserId: customerUserId);

        var ticketRepo = new Mock<IRepairTicketRepository>();
        ticketRepo.Setup(r => r.GetByTicketCodeForQuoteActionAsync(ticket.TicketCode)).ReturnsAsync(ticket);

        var statusRepo = new Mock<IRepairStatusRepository>();
        statusRepo.Setup(r => r.GetByCodeAsync(RepairStatusCodes.InRepair))
            .ReturnsAsync(Status(5, RepairStatusCodes.InRepair, "Đang sửa chữa"));

        var currentUser = new Mock<ICurrentUserService>();
        currentUser.SetupGet(c => c.UserId).Returns(customerUserId);

        var handler = new PublicApproveQuoteCommandHandler(
            ticketRepo.Object,
            statusRepo.Object,
            currentUser.Object,
            CreateImmediateUnitOfWorkMock().Object,
            new Mock<INotificationService>().Object,
            new Mock<ILogger<PublicApproveQuoteCommandHandler>>().Object);

        var result = await handler.Handle(
            new PublicApproveQuoteCommand(ticket.TicketCode, quote.Id, null),
            CancellationToken.None);

        Assert.Equal("Approved", result.Status);
        Assert.Equal(customerUserId, ticket.StatusHistories.Last().ChangedByUserId);
    }

    [Fact]
    public async Task PublicApproveQuote_TicketNotWaitingApproval_ThrowsDomainException()
    {
        var (ticket, quote) = CreateTicketWaitingApproval(customerPhone: "0901234567", customerUserId: null);
        quote.Approve();
        ticket.ApproveQuote(Status(5, RepairStatusCodes.InRepair), ticket.ReceptionistId);

        var ticketRepo = new Mock<IRepairTicketRepository>();
        ticketRepo.Setup(r => r.GetByTicketCodeForQuoteActionAsync(ticket.TicketCode)).ReturnsAsync(ticket);

        var currentUser = new Mock<ICurrentUserService>();
        currentUser.SetupGet(c => c.UserId).Returns((Guid?)null);

        var handler = new PublicApproveQuoteCommandHandler(
            ticketRepo.Object,
            new Mock<IRepairStatusRepository>().Object,
            currentUser.Object,
            CreateImmediateUnitOfWorkMock().Object,
            new Mock<INotificationService>().Object,
            new Mock<ILogger<PublicApproveQuoteCommandHandler>>().Object);

        await Assert.ThrowsAsync<DomainException>(() => handler.Handle(
            new PublicApproveQuoteCommand(ticket.TicketCode, quote.Id, "0901234567"),
            CancellationToken.None));
    }

    [Fact]
    public async Task PublicRejectQuote_GuestWithMatchingPhoneAndReason_RejectsQuoteAndKeepsTicketWaitingApproval()
    {
        var (ticket, quote) = CreateTicketWaitingApproval(customerPhone: "0901234567", customerUserId: null);

        var ticketRepo = new Mock<IRepairTicketRepository>();
        ticketRepo.Setup(r => r.GetByTicketCodeForQuoteActionAsync(ticket.TicketCode)).ReturnsAsync(ticket);

        var currentUser = new Mock<ICurrentUserService>();
        currentUser.SetupGet(c => c.UserId).Returns((Guid?)null);

        var handler = new PublicRejectQuoteCommandHandler(
            ticketRepo.Object,
            currentUser.Object,
            CreateImmediateUnitOfWorkMock().Object,
            new Mock<ILogger<PublicRejectQuoteCommandHandler>>().Object);

        var result = await handler.Handle(
            new PublicRejectQuoteCommand(ticket.TicketCode, quote.Id, "0901234567", "Giá cao quá"),
            CancellationToken.None);

        Assert.Equal("QuoteRejected", result.Status);
        Assert.Equal("Giá cao quá", result.RejectReason);
        Assert.Equal(QuoteStatus.QuoteRejected, quote.Status);
        Assert.Equal(RepairStatusCodes.WaitingApproval, ticket.Status.Code);
        ticketRepo.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task PublicRejectQuote_GuestWithWrongPhone_ThrowsForbiddenException()
    {
        var (ticket, quote) = CreateTicketWaitingApproval(customerPhone: "0901234567", customerUserId: null);

        var ticketRepo = new Mock<IRepairTicketRepository>();
        ticketRepo.Setup(r => r.GetByTicketCodeForQuoteActionAsync(ticket.TicketCode)).ReturnsAsync(ticket);

        var currentUser = new Mock<ICurrentUserService>();
        currentUser.SetupGet(c => c.UserId).Returns((Guid?)null);

        var handler = new PublicRejectQuoteCommandHandler(
            ticketRepo.Object,
            currentUser.Object,
            CreateImmediateUnitOfWorkMock().Object,
            new Mock<ILogger<PublicRejectQuoteCommandHandler>>().Object);

        await Assert.ThrowsAsync<ForbiddenException>(() => handler.Handle(
            new PublicRejectQuoteCommand(ticket.TicketCode, quote.Id, "0988777666", "Không đồng ý"),
            CancellationToken.None));
    }

    [Fact]
    public async Task PublicRejectQuote_TicketNotWaitingApproval_ThrowsDomainException()
    {
        var (ticket, quote) = CreateTicketWaitingApproval(customerPhone: "0901234567", customerUserId: null);
        quote.Approve();
        ticket.ApproveQuote(Status(5, RepairStatusCodes.InRepair), ticket.ReceptionistId);

        var ticketRepo = new Mock<IRepairTicketRepository>();
        ticketRepo.Setup(r => r.GetByTicketCodeForQuoteActionAsync(ticket.TicketCode)).ReturnsAsync(ticket);

        var currentUser = new Mock<ICurrentUserService>();
        currentUser.SetupGet(c => c.UserId).Returns((Guid?)null);

        var handler = new PublicRejectQuoteCommandHandler(
            ticketRepo.Object,
            currentUser.Object,
            CreateImmediateUnitOfWorkMock().Object,
            new Mock<ILogger<PublicRejectQuoteCommandHandler>>().Object);

        await Assert.ThrowsAsync<DomainException>(() => handler.Handle(
            new PublicRejectQuoteCommand(ticket.TicketCode, quote.Id, "0901234567", "Từ chối"),
            CancellationToken.None));
    }

    [Theory]
    [InlineData("INVALID", true, false)]
    [InlineData("RT-20261122-1234", false, false)]
    [InlineData("RT-20261122-1234", true, true)]
    public void PublicApproveQuoteCommandValidator_ValidatesTicketCodeAndQuoteId(
        string ticketCode,
        bool validQuoteId,
        bool expectedValid)
    {
        var validator = new PublicApproveQuoteCommandValidator();
        var cmd = new PublicApproveQuoteCommand(
            ticketCode,
            validQuoteId ? Guid.NewGuid() : Guid.Empty,
            "0901234567");

        Assert.Equal(expectedValid, validator.Validate(cmd).IsValid);
    }

    [Theory]
    [InlineData("INVALID", true, "Lý do hợp lệ", false)]
    [InlineData("RT-20261122-1234", false, "Lý do hợp lệ", false)]
    [InlineData("RT-20261122-1234", true, "", false)]
    [InlineData("RT-20261122-1234", true, "Giá cao", true)]
    public void PublicRejectQuoteCommandValidator_ValidatesTicketCodeQuoteIdAndReason(
        string ticketCode,
        bool validQuoteId,
        string reason,
        bool expectedValid)
    {
        var validator = new PublicRejectQuoteCommandValidator();
        var cmd = new PublicRejectQuoteCommand(
            ticketCode,
            validQuoteId ? Guid.NewGuid() : Guid.Empty,
            "0901234567",
            reason);

        Assert.Equal(expectedValid, validator.Validate(cmd).IsValid);
    }
}
