using CRQS.Data;
using CRQS.Queries;
using MediatR;

namespace CRQS.Handlers
{
    public class GetOrdersHandler : IRequestHandler<GetOrdersQuery, IEnumerable<Models.Order>>
    {
        private readonly FakeDataStore _fakeDataStore;

        public GetOrdersHandler(FakeDataStore fakeDataStore) => _fakeDataStore = fakeDataStore;
        public async Task<IEnumerable<Models.Order>> Handle(GetOrdersQuery request, CancellationToken cancellationToken)
        {
            var orders = _fakeDataStore.GetOrders();
            return await Task.FromResult(orders);
        }
    }
}
