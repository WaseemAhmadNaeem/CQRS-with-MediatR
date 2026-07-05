using CRQS.Commands;
using CRQS.Data;
using CRQS.Models;
using MediatR;

namespace CRQS.Handlers
{
    public class AddOrderHandler : IRequestHandler<AddOrderCommand, Order>
    {
        private readonly FakeDataStore _fakeDataStore;

        public AddOrderHandler(FakeDataStore fakeDataStore) => _fakeDataStore = fakeDataStore;

        public async Task<Order> Handle(AddOrderCommand request, CancellationToken cancellationToken)
        {
            _fakeDataStore.AddOrder(request.Order);
            return request.Order;
        }
    }
}
