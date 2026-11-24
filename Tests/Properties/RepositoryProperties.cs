using System.Linq;
using FluentAssertions;
using FsCheck.Xunit;
using Shopping_Cart_System.Domain;
using Shopping_Cart_System.Tests.Arbitraries;
using Xunit;

namespace Shopping_Cart_System.Tests.Properties
{
    // Властивості сервісу збереження кошиків (CartService + InMemoryCartRepository).
    public class RepositoryProperties
    {
        // P5 · Оракул: CartService.SaveCart дає той самий результат, що й прямий виклик
        // InMemoryCartRepository.Save. Кожен шлях має власний репозиторій.
        [Property(Arbitrary = new[] { typeof(ShopArbitraries) })]
        public void Service_save_matches_direct_repository_save(CartItem[] items)
        {
            var carts = items.Select(i =>
            {
                var cart = new ShoppingCart();
                cart.Add(i.Product, i.Quantity);
                return cart;
            }).ToList();

            var viaServiceRepo = new InMemoryCartRepository();
            var service = new CartService(viaServiceRepo);
            var directRepo = new InMemoryCartRepository();

            foreach (var cart in carts)
            {
                service.SaveCart(cart);
                directRepo.Save(cart);
            }

            viaServiceRepo.All().Should().Equal(directRepo.All());
        }
    }
}
