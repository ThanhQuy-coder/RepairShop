using RepairShop.Domain.Common.Exceptions;

namespace RepairShop.Domain.Modules.Tickets.Exceptions;

public class InvalidTicketOperationException : DomainException
{
    public InvalidTicketOperationException(string message) : base(message) { }
}
