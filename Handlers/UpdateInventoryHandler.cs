using CRQS.Data;
using CRQS.Notifications;
using MediatR;

namespace CRQS.Handlers
{
    public class UpdateInventoryHandler : INotificationHandler<UpdateInventoryNotification>
    {
        private readonly FakeDataStore _fakeDataStore;
        public UpdateInventoryHandler(FakeDataStore fakeDataStore) => _fakeDataStore = fakeDataStore;
        public async Task Handle(UpdateInventoryNotification notification, CancellationToken cancellationToken)
        {
            await _fakeDataStore.UpdateInventoryAsync(notification.Order);
            await Task.CompletedTask;
        }
    }
}
