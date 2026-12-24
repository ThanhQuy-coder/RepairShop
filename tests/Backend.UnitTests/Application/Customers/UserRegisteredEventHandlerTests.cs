using Moq;
using RepairShop.Application.Modules.Customers.EventHandlers;
using RepairShop.Application.Modules.Customers.Persistence;
using RepairShop.Application.Modules.Identity.Contracts.Events;
using RepairShop.Domain.Common.Exceptions;
using RepairShop.Domain.Modules.Customers.Entities;

namespace RepairShop.UnitTests.Application.Customers;

public sealed class UserRegisteredEventHandlerTests
{
    [Fact]
    public async Task Handle_WhenMatchingWalkInCustomerExists_LinksUser()
    {
        var customer = new Customer("Nguyễn Văn A", "0901234567");
        var repo = new Mock<ICustomerRepository>();
        repo.Setup(r => r.GetByPhoneAsync("0901234567")).ReturnsAsync(customer);

        var userId = Guid.NewGuid();
        var handler = new UserRegisteredEventHandler(repo.Object);

        await handler.Handle(
            new UserRegisteredIntegrationEvent(userId, "Nguyễn Văn A", "a@example.com", "0901234567"),
            CancellationToken.None);

        Assert.Equal(userId, customer.UserId);
        repo.Verify(r => r.Update(customer), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenCustomerAlreadyLinkedToAnotherUser_ThrowsDomainException()
    {
        var customer = new Customer("Nguyễn Văn A", "0901234567", userId: Guid.NewGuid());
        var repo = new Mock<ICustomerRepository>();
        repo.Setup(r => r.GetByPhoneAsync("0901234567")).ReturnsAsync(customer);

        var handler = new UserRegisteredEventHandler(repo.Object);

        await Assert.ThrowsAsync<DomainException>(() => handler.Handle(
            new UserRegisteredIntegrationEvent(Guid.NewGuid(), "Nguyễn Văn A", "a@example.com", "0901234567"),
            CancellationToken.None));
    }

    [Fact]
    public async Task Handle_WhenPhoneIsEmptyOrNoCustomer_DoesNothing()
    {
        var repo = new Mock<ICustomerRepository>();
        repo.Setup(r => r.GetByPhoneAsync("0999999999")).ReturnsAsync((Customer?)null);

        var handler = new UserRegisteredEventHandler(repo.Object);

        await handler.Handle(
            new UserRegisteredIntegrationEvent(Guid.NewGuid(), "B", "b@example.com", null),
            CancellationToken.None);
        await handler.Handle(
            new UserRegisteredIntegrationEvent(Guid.NewGuid(), "B", "b@example.com", "0999999999"),
            CancellationToken.None);

        repo.Verify(r => r.Update(It.IsAny<Customer>()), Times.Never);
    }
}
