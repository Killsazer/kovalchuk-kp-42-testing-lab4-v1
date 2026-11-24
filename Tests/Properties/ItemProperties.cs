using System;
using FluentAssertions;
using FsCheck.Xunit;
using Shopping_Cart_System.Domain;
using Shopping_Cart_System.Tests.Arbitraries;
using Xunit;

namespace Shopping_Cart_System.Tests.Properties
{
    // Властивості окремої позиції кошика (CartItem).
    public class ItemProperties
    {
        // P1 · Туди й назад: Increase(a), потім Decrease(a) -> кількість як була.
        [Property(Arbitrary = new[] { typeof(ShopArbitraries) })]
        public void Increase_then_decrease_restores_quantity(CartItem item, int amount)
        {
            // власна копія: згенерований FsCheck об'єкт не змінюємо
            var copy = new CartItem(item.Product, item.Quantity);
            int before = copy.Quantity;

            copy.Increase(amount);
            copy.Decrease(amount);

            copy.Quantity.Should().Be(before);
        }

        // P2 · Інваріант-обмеження (тест винятку): позицію з кількістю <= 0
        // створити неможливо - конструктор кидає ArgumentException.
        // Некоректна кількість будується з валідної q >= 1 як 1 - q, тож перевіряються 0, -1, -2, ...
        [Property(Arbitrary = new[] { typeof(ShopArbitraries) })]
        public void Constructor_with_non_positive_quantity_throws(Product product, int q)
        {
            int nonPositive = 1 - q;

            Action act = () => new CartItem(product, nonPositive);

            act.Should().Throw<ArgumentException>();
        }

        // P2 · Інваріант-обмеження (тест винятку): кількість не стає меншою за 1 -
        // Decrease на всю кількість або більше кидає InvalidOperationException,
        // кількість не змінюється.
        [Property(Arbitrary = new[] { typeof(ShopArbitraries) })]
        public void Decrease_by_whole_quantity_or_more_throws(CartItem item, int extra)
        {
            // власна копія: згенерований FsCheck об'єкт не змінюємо
            var copy = new CartItem(item.Product, item.Quantity);
            int before = copy.Quantity;
            int tooMuch = before - 1 + extra; // extra >= 1, тому tooMuch >= Quantity (межа: extra = 1)

            Action act = () => copy.Decrease(tooMuch);

            act.Should().Throw<InvalidOperationException>();
            copy.Quantity.Should().Be(before);
        }
    }
}
