using CRQS.Models;
using MediatR;

namespace CRQS.Notifications
{
    public record UpdateInventoryNotification(Order Order) : INotification;
}
