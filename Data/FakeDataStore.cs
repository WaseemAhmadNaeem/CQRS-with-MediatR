using CRQS.Models;

namespace CRQS.Data
{
    public class FakeDataStore
    {
        private  List<Models.Order> _orders = new List<Models.Order>
        {
            new Models.Order { Id = 1, Address = "123 Main St", ItemCount = 3 },
            new Models.Order { Id = 2, Address = "456 Elm St", ItemCount = 5 },
            new Models.Order { Id = 3, Address = "789 Oak St", ItemCount = 2 }
        };

        public Order GetOrderById(int id)
        {
            return _orders.Single(x => x.Id == id);
        }

        public  List<Models.Order> GetOrders()
        {
            return _orders;
        }
        public  void AddOrder(Models.Order order)
        {
            _orders.Add(order);
        }
        public  void UpdateOrder(Models.Order order)
        {
            var existingOrder = _orders.FirstOrDefault(o => o.Id == order.Id);
            if (existingOrder != null)
            {
                existingOrder.Address = order.Address;
                existingOrder.ItemCount = order.ItemCount;
            }
        }
        public  void DeleteOrder(int id)
        {
            var orderToRemove = _orders.FirstOrDefault(o => o.Id == id);
            if (orderToRemove != null)
            {
                _orders.Remove(orderToRemove);
            }
        }

        public async Task UpdateInventoryAsync(Order order)
        {
            _orders.Single(x => x.Id == order.Id).ItemCount--;
            await Task.CompletedTask;
        }
    }
}
