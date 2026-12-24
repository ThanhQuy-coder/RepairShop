using RepairShop.Application.Modules.Notifications.Contracts;
using RepairShop.Shared.Authorization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Moq;
using RepairShop.Application.Common.Exceptions;
using RepairShop.Application.Common.Interfaces;
using RepairShop.Application.Modules.AIAdvisory.Commands.GetAIAdvice;
using RepairShop.Application.Modules.AIAdvisory.Validators;
using RepairShop.Application.Modules.Appointments.DTOs;
using RepairShop.Application.Modules.Appointments.Persistence;
using RepairShop.Application.Modules.Appointments.Queries;
using RepairShop.Application.Modules.Billing.Commands;
using RepairShop.Application.Modules.Billing.Persistence;
using RepairShop.Application.Modules.Billing.Validators;
using RepairShop.Application.Modules.Quotes.Contracts;
using RepairShop.Application.Modules.Tickets.Contracts;
using RepairShop.Application.Modules.Catalog.Contracts;
using RepairShop.Application.Modules.Customers.Commands;
using RepairShop.Application.Modules.Customers.Contracts;
using RepairShop.Application.Modules.Customers.Persistence;
using RepairShop.Application.Modules.Customers.Validators;
using RepairShop.Application.Modules.Inventory.Commands;
using RepairShop.Application.Modules.Inventory.Contracts;
using RepairShop.Application.Modules.Inventory.Contracts.DTOs;
using RepairShop.Application.Modules.Inventory.Validators;
using RepairShop.Application.Modules.Quotes.Commands;
using RepairShop.Application.Modules.Quotes.Persistence;
using RepairShop.Application.Modules.Quotes.Queries;
using RepairShop.Application.Modules.Tickets.Commands;
using RepairShop.Application.Modules.Tickets.Persistence;
using RepairShop.Application.Modules.Tickets.Queries;
using RepairShop.Application.Modules.Warranty.Persistence;
using RepairShop.Application.Modules.Warranty.Queries;
using RepairShop.Domain.Common;
using RepairShop.Domain.Common.Enums;
using RepairShop.Domain.Common.Exceptions;
using RepairShop.Domain.Modules.Customers.Entities;
using RepairShop.Domain.Modules.Inventory.Entities;
using RepairShop.Domain.Modules.Quotes.Entities;
using RepairShop.Domain.Modules.Quotes.Enums;
using RepairShop.Domain.Modules.Tickets.Entities;
using RepairShop.Domain.Modules.Tickets.Enums;
using RepairShop.Infrastructure.Identity;

namespace RepairShop.UnitTests.Application.Handlers;

public class Phase0IssFixesTests
{
    private static RepairStatus Status(int id, string code) => new(id, code, code, id);

    private static RepairTicket CreateDiagnosingTicket(Guid staffId, Guid techId)
    {
        var ticket = new RepairTicket(
            "REP-20261125-0001",
            Guid.NewGuid(),
            Guid.NewGuid(),
            staffId,
            "Lỗi màn hình",
            Status(1, RepairStatusCodes.CheckedIn));
        ticket.AssignTechnician(techId, Status(2, RepairStatusCodes.Assigned), staffId);
        ticket.StartDiagnosis(Status(3, RepairStatusCodes.Diagnosing), techId);
        ticket.SubmitDiagnosis("Vỡ màn hình", "Va đập", "Thay màn hình", null);
        return ticket;
    }

    [Fact]
    public async Task ISS001_UpdateCustomer_UpdatesProfile_AndValidatesPhoneUniqueness()
    {
        var repo = new Mock<ICustomerRepository>();
        var customer = new Customer("Nguyễn Văn A", "0901111111", "a@test.com", "Hà Nội");
        var otherCustomer = new Customer("Nguyễn Văn B", "0902222222");

        repo.Setup(r => r.GetByIdAsync(customer.Id)).ReturnsAsync(customer);
        repo.Setup(r => r.GetByPhoneAsync("0903333333")).ReturnsAsync((Customer?)null);
        repo.Setup(r => r.GetByPhoneAsync("0902222222")).ReturnsAsync(otherCustomer);

        var handler = new UpdateCustomerCommandHandler(repo.Object);

        var updated = await handler.Handle(
            new UpdateCustomerCommand(customer.Id, "Nguyễn Văn A Mới", "0903333333", "new@test.com", "TP.HCM"),
            CancellationToken.None);

        Assert.Equal("Nguyễn Văn A Mới", updated.FullName);
        Assert.Equal("0903333333", updated.Phone);
        Assert.Equal("new@test.com", updated.Email);
        Assert.Equal("TP.HCM", updated.Address);
        repo.Verify(r => r.Update(customer), Times.Once);
        repo.Verify(r => r.SaveChangesAsync(), Times.Once);

        await Assert.ThrowsAsync<DomainException>(() => handler.Handle(
            new UpdateCustomerCommand(customer.Id, "A", "0902222222", null, null),
            CancellationToken.None));

        await Assert.ThrowsAsync<NotFoundException>(() => handler.Handle(
            new UpdateCustomerCommand(Guid.NewGuid(), "A", "0909999999", null, null),
            CancellationToken.None));
    }

    [Fact]
    public void ISS001_UpdateCustomerValidator_EnforcesRequiredFields()
    {
        var validator = new UpdateCustomerCommandValidator();

        Assert.True(validator.Validate(
            new UpdateCustomerCommand(Guid.NewGuid(), "Trần B", "0901234567", "b@test.com", "Đà Nẵng")).IsValid);
        Assert.False(validator.Validate(
            new UpdateCustomerCommand(Guid.Empty, "Trần B", "0901234567", null, null)).IsValid);
        Assert.False(validator.Validate(
            new UpdateCustomerCommand(Guid.NewGuid(), "", "0901234567", null, null)).IsValid);
        Assert.False(validator.Validate(
            new UpdateCustomerCommand(Guid.NewGuid(), "Trần B", "0901234567", "not-an-email", null)).IsValid);
    }

    [Fact]
    public async Task ISS002_CreateQuote_TracksStatusHistoryOnlyForFirstQuote_NotRequote()
    {
        var staffId = Guid.NewGuid();
        var techId = Guid.NewGuid();
        var part = new Part("Màn hình OLED", "SCR-001", 500000m, 900000m, "Screen", "Phone", "cái", 2);

        var ticketWorkflow = new Mock<ITicketWorkflowContract>();
        var quoteRepo = new Mock<IQuoteRepository>();
        var currentUser = new Mock<ICurrentUserService>();
        var customerRepo = new Mock<ICustomerLookupContract>();
        var serviceCatalog = new Mock<IServiceCatalogContract>();
        var inventoryRead = new Mock<IInventoryReadContract>();
        var notificationService = new Mock<INotificationService>();
        var uow = new Mock<IUnitOfWork>();
        uow.Setup(u => u.ExecuteInTransactionAsync(It.IsAny<Func<Task>>(), It.IsAny<CancellationToken>()))
            .Returns<Func<Task>, CancellationToken>((op, _) => op());
        var logger = new Mock<ILogger<CreateQuoteCommandHandler>>();

        currentUser.Setup(u => u.UserId).Returns(staffId);
        inventoryRead.Setup(p => p.GetPartsByIdsAsync(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, PartSummaryDto>
            {
                [part.Id] = new(part.Id, part.Name, part.Sku, part.Category, part.CompatibleDeviceType, part.CostPrice, part.UnitPrice, part.Unit, part.MinStockThreshold, part.IsActive, part.IsDeleted)
            });

        var handler = new CreateQuoteCommandHandler(
            ticketWorkflow.Object,
            quoteRepo.Object,
            currentUser.Object,
            customerRepo.Object,
            serviceCatalog.Object,
            inventoryRead.Object,
            notificationService.Object,
            uow.Object,
            logger.Object);

        // 1. First quote -> submits quote workflow transition once
        var firstTicket = CreateDiagnosingTicket(staffId, techId);
        ticketWorkflow.Setup(r => r.GetQuoteWorkflowContextAsync(firstTicket.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TicketQuoteWorkflowContextDto(firstTicket.Id, firstTicket.TicketCode, RepairStatusCodes.Diagnosing, firstTicket.CustomerId, null, "0901234567", staffId, techId, "Vỡ màn hình", DeviceType.Phone));
        quoteRepo.Setup(r => r.GetByTicketIdAsync(firstTicket.Id, It.IsAny<CancellationToken>())).ReturnsAsync([]);

        await handler.Handle(
            new CreateQuoteCommand(firstTicket.Id, "Báo giá lần 1", [new QuoteItemInput("Part", 1, part.Id, null)]),
            CancellationToken.None);

        ticketWorkflow.Verify(r => r.SubmitQuoteAsync(firstTicket.Id, staffId, null, It.IsAny<CancellationToken>()), Times.Once);

        // 2. Requote -> must NOT call SubmitQuoteAsync again
        ticketWorkflow.Invocations.Clear();
        var requoteTicket = CreateDiagnosingTicket(staffId, techId);
        var rejectedQuote = new Quote(requoteTicket.Id, "Báo giá cũ", staffId);
        rejectedQuote.AddItem(QuoteItemType.Part, part.Name, 1, part.UnitPrice, partId: part.Id);
        rejectedQuote.Reject("Giá cao");
        ticketWorkflow.Setup(r => r.GetQuoteWorkflowContextAsync(requoteTicket.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TicketQuoteWorkflowContextDto(requoteTicket.Id, requoteTicket.TicketCode, RepairStatusCodes.WaitingApproval, requoteTicket.CustomerId, null, "0901234567", staffId, techId, "Vỡ màn hình", DeviceType.Phone));
        quoteRepo.Setup(r => r.GetByTicketIdAsync(requoteTicket.Id, It.IsAny<CancellationToken>())).ReturnsAsync([rejectedQuote]);

        var requoteRes = await handler.Handle(
            new CreateQuoteCommand(requoteTicket.Id, "Báo giá lần 2", [new QuoteItemInput("Part", 1, part.Id, null)]),
            CancellationToken.None);

        Assert.Equal(2, requoteRes.Version);
        Assert.Equal(QuoteStatus.NeedsRequote, rejectedQuote.Status);
        ticketWorkflow.Verify(r => r.SubmitQuoteAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<string?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ISS006_CreateInvoiceValidatorAndHandler_RejectInvalidPaymentMethodWithDomainException()
    {
        var validator = new CreateInvoiceCommandValidator();
        Assert.True(validator.Validate(new CreateInvoiceCommand(Guid.NewGuid(), "Cash")).IsValid);
        Assert.True(validator.Validate(new CreateInvoiceCommand(Guid.NewGuid(), "transfer")).IsValid);
        Assert.False(validator.Validate(new CreateInvoiceCommand(Guid.NewGuid(), "Crypto")).IsValid);
        Assert.False(validator.Validate(new CreateInvoiceCommand(Guid.Empty, "Cash")).IsValid);

        var staffId = Guid.NewGuid();
        var techId = Guid.NewGuid();
        var ticket = CreateDiagnosingTicket(staffId, techId);
        var quote = new Quote(ticket.Id, "Báo giá", staffId);
        quote.AddItem(QuoteItemType.Service, "Thay pin", 1, 300000m, serviceId: Guid.NewGuid());
        quote.Approve();

        var ticketLookup = new Mock<ITicketLookupContract>();
        var quoteLookup = new Mock<IQuoteLookupContract>();
        var invoiceRepo = new Mock<IInvoiceRepository>();
        var currentUser = new Mock<ICurrentUserService>();
        currentUser.Setup(u => u.UserId).Returns(staffId);
        ticketLookup.Setup(r => r.GetAccessSummaryAsync(ticket.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TicketAccessSummaryDto(ticket.Id, ticket.TicketCode, RepairStatusCodes.ReadyForPickup, ticket.CustomerId, null, techId, DeviceType.Phone));
        quoteLookup.Setup(q => q.GetApprovedByTicketIdAsync(ticket.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ApprovedQuoteSummaryDto(quote.Id, quote.TotalAmount));
        invoiceRepo.Setup(r => r.ExistsByTicketIdAsync(ticket.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var handler = new CreateInvoiceCommandHandler(
            ticketLookup.Object, quoteLookup.Object, invoiceRepo.Object, currentUser.Object);

        await Assert.ThrowsAsync<DomainException>(
            () => handler.Handle(new CreateInvoiceCommand(ticket.Id, "InvalidMethod"), CancellationToken.None));
    }

    [Fact]
    public void ISS009_CurrentUserService_ReadsJwtEmailClaimWithFallback()
    {
        var httpAccessor = new Mock<IHttpContextAccessor>();

        var jwtContext = new Mock<HttpContext>();
        jwtContext.Setup(c => c.User).Returns(new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(JwtRegisteredClaimNames.Email, "jwt@repairshop.vn"),
        ])));
        httpAccessor.Setup(a => a.HttpContext).Returns(jwtContext.Object);

        var service = new CurrentUserService(httpAccessor.Object);
        Assert.Equal("jwt@repairshop.vn", service.Email);

        var fallbackContext = new Mock<HttpContext>();
        fallbackContext.Setup(c => c.User).Returns(new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(ClaimTypes.Email, "legacy@repairshop.vn"),
        ])));
        httpAccessor.Setup(a => a.HttpContext).Returns(fallbackContext.Object);

        Assert.Equal("legacy@repairshop.vn", service.Email);
    }

    [Fact]
    public async Task ISS010_AppointmentDetailAndLookupHandlers_PreserveTypeAndParentTicketId()
    {
        var parentTicketId = Guid.NewGuid();
        var appointmentId = Guid.NewGuid();
        var dto = new AppointmentDetailResponse(
            appointmentId,
            "Khách BH",
            "0901234567",
            "Phone",
            "Apple",
            "iPhone 15",
            "SN123",
            "Bảo hành loa rè",
            DateOnly.FromDateTime(DateTime.UtcNow.AddDays(2)),
            Guid.NewGuid(),
            new TimeOnly(9, 0),
            new TimeOnly(10, 0),
            "Pending",
            null,
            DateTime.UtcNow,
            "WarrantyRevisit",
            parentTicketId);

        var repo = new Mock<IAppointmentRepository>();
        repo.Setup(r => r.GetDetailByIdAsync(appointmentId)).ReturnsAsync(dto);
        repo.Setup(r => r.GetByLookupAsync(It.IsAny<string>(), "0901234567")).ReturnsAsync(dto);

        var detailRes = await new GetAppointmentDetailQueryHandler(repo.Object)
            .Handle(new GetAppointmentDetailQuery(appointmentId), CancellationToken.None);
        var lookupRes = await new LookupAppointmentQueryHandler(repo.Object)
            .Handle(new LookupAppointmentQuery("123456", "0901234567"), CancellationToken.None);

        Assert.Equal("WarrantyRevisit", detailRes.Type);
        Assert.Equal(parentTicketId, detailRes.ParentTicketId);
        Assert.Equal("WarrantyRevisit", lookupRes.Type);
        Assert.Equal(parentTicketId, lookupRes.ParentTicketId);
    }

    [Fact]
    public async Task ISS013_TechnicianNotAssignedToTicket_IsForbiddenFromQuotesWarrantyAndImages()
    {
        var staffId = Guid.NewGuid();
        var assignedTechId = Guid.NewGuid();
        var otherTechId = Guid.NewGuid();
        var ticket = CreateDiagnosingTicket(staffId, assignedTechId);

        var ticketRepo = new Mock<IRepairTicketRepository>();
        ticketRepo.Setup(r => r.GetByIdAsync(ticket.Id)).ReturnsAsync(ticket);

        var ticketLookup = new Mock<ITicketLookupContract>();
        ticketLookup.Setup(r => r.GetAccessSummaryAsync(ticket.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TicketAccessSummaryDto(ticket.Id, ticket.TicketCode, RepairStatusCodes.Diagnosing, ticket.CustomerId, null, assignedTechId, DeviceType.Phone));

        var currentUser = new Mock<ICurrentUserService>();
        currentUser.Setup(u => u.UserId).Returns(otherTechId);
        currentUser.Setup(u => u.Role).Returns(Roles.Technician);

        var fileStorage = new Mock<IFileStorageService>();
        var logger = new Mock<ILogger<UploadTicketImageCommandHandler>>();

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            new GetTicketQuotesQueryHandler(ticketLookup.Object, new Mock<IQuoteRepository>().Object, currentUser.Object)
                .Handle(new GetTicketQuotesQuery(ticket.Id), CancellationToken.None));

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            new GetWarrantyByTicketQueryHandler(ticketLookup.Object, new Mock<IWarrantyRepository>().Object, currentUser.Object)
                .Handle(new GetWarrantyByTicketQuery(ticket.Id), CancellationToken.None));

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            new GetTicketImagesQueryHandler(ticketRepo.Object, currentUser.Object)
                .Handle(new GetTicketImagesQuery(ticket.Id), CancellationToken.None));

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            new UploadTicketImageCommandHandler(ticketRepo.Object, fileStorage.Object, currentUser.Object, logger.Object)
                .Handle(new UploadTicketImageCommand(ticket.Id, Stream.Null, "a.jpg", ImageType.BeforeRepair, null),
                    CancellationToken.None));
    }

    [Theory]
    [InlineData("Phone", true)]
    [InlineData("Laptop", true)]
    [InlineData("Electronics", true)]
    [InlineData("Tablet", true)]
    [InlineData("Smartwatch", true)]
    [InlineData("Printer", false)]
    public void ISS016_PartAndAiValidators_AcceptAllFiveDeviceTypes(string deviceType, bool expectedValid)
    {
        var partValidator = new CreatePartCommandValidator();
        var aiValidator = new GetAIAdviceCommandValidator();

        var partRes = partValidator.Validate(
            new CreatePartCommand("Pin", "SKU-99", 100, 200, null, deviceType, "cái", 0));
        var aiRes = aiValidator.Validate(
            new GetAIAdviceCommand(deviceType, "Apple", "Device", "Không lên nguồn"));

        Assert.Equal(expectedValid, partRes.IsValid);
        Assert.Equal(expectedValid, aiRes.IsValid);
    }
}
