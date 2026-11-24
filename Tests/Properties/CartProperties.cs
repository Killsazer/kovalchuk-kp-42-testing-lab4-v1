using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using FsCheck;
using FsCheck.Fluent;
using FsCheck.Xunit;
using Shopping_Cart_System.Domain;
using Shopping_Cart_System.Tests.Arbitraries;
using Xunit;

namespace Shopping_Cart_System.Tests.Properties
{
    // Властивості кошика (ShoppingCart). Кошик окремого генератора не має:
    // його створює метод Fill з масиву Product[], який генерує FsCheck.
    public class CartProperties
    {
        // Новий незалежний кошик, наповнений товарами (по одній одиниці кожного).
        // Виклик Fill двічі дає дві окремі копії для двох шляхів виконання.
        private static ShoppingCart Fill(IEnumerable<Product> products)
        {
            var cart = new ShoppingCart();
            foreach (var p in products)
                cart.Add(p, 1);
            return cart;
        }

        private static int QuantityOf(ShoppingCart cart, string productId)
            => cart.Items.Single(i => i.Product.Id == productId).Quantity;

        // P4 · Різні шляхи: Add(p, a) + Add(p, b) = Add(p, a + b).
        [Property(Arbitrary = new[] { typeof(ShopArbitraries) })]
        public void Adding_twice_equals_adding_sum(Product[] basket, Product product, int a, int b)
        {
            var twoSteps = Fill(basket); // шлях 1 - власна копія
            var oneStep = Fill(basket);  // шлях 2 - власна копія

            twoSteps.Add(product, a);
            twoSteps.Add(product, b);
            oneStep.Add(product, a + b);

            twoSteps.TotalPrice().Should().Be(oneStep.TotalPrice());
            QuantityOf(twoSteps, product.Id).Should().Be(QuantityOf(oneStep, product.Id));
        }

        // P6 · Метаморфічна: 2 × кількість товару -> 2 × вартість кошика.
        [Property(Arbitrary = new[] { typeof(ShopArbitraries) })]
        public void Double_quantity_doubles_total(Product product, int q)
        {
            var single = new ShoppingCart();
            var doubled = new ShoppingCart();

            single.Add(product, q);
            doubled.Add(product, 2 * q);

            doubled.TotalPrice().Should().Be(2 * single.TotalPrice());
        }

        // P2 · Інваріант стану: на початку і після кожного кроку випадкових дій
        // (Add нового чи наявного товару, Decrease чи Remove наявної позиції):
        // кожна кількість >= 1, позицій стільки, скільки різних Id у кошику,
        // вартість >= 0. Дію на кроці k обирає choices[k]; виконуються лише
        // допустимі дії, тому винятків немає.
        [Property(Arbitrary = new[] { typeof(ShopArbitraries) })]
        public void Cart_invariant_holds_after_any_adds(CartItem[] items, int[] choices)
        {
            var cart = new ShoppingCart();
            var ids = new HashSet<string>(); // модель: які Id зараз у кошику

            void InvariantHolds()
            {
                // All, а не OnlyContain: для порожнього кошика All дає true
                cart.Items.All(i => i.Quantity >= 1).Should().BeTrue();
                cart.Items.Should().HaveCount(ids.Count);
                cart.TotalPrice().Should().BeGreaterThanOrEqualTo(0m);
            }

            InvariantHolds();
            for (int k = 0; k < items.Length; k++)
            {
                var item = items[k];
                int choice = choices.Length == 0 ? 0 : choices[k % choices.Length];
                // наявна позиція для Decrease / Remove (null, якщо кошик порожній)
                var target = cart.Items.Count == 0
                    ? null
                    : cart.Items.ElementAt(item.Quantity % cart.Items.Count);

                if (choice % 4 == 2 && target != null && target.Quantity > 1)
                {
                    int amount = 1 + choice % (target.Quantity - 1); // 1..Quantity-1
                    cart.Decrease(target.Product.Id, amount);
                }
                else if (choice % 4 == 3 && target != null)
                {
                    cart.Remove(target.Product.Id);
                    ids.Remove(target.Product.Id);
                }
                else
                {
                    cart.Add(item.Product, item.Quantity);
                    ids.Add(item.Product.Id);
                }

                InvariantHolds();
            }
        }

        // P7 · Легко перевірити: загальна кількість одиниць у кошику дорівнює сумі доданих кількостей
        // (результат перевіряється простим підрахунком, без формули вартості з домену).
        [Property(Arbitrary = new[] { typeof(ShopArbitraries) })]
        public void Total_units_equal_sum_of_added_quantities(CartItem[] items)
        {
            var cart = new ShoppingCart();

            foreach (var item in items)
                cart.Add(item.Product, item.Quantity);

            cart.Items.Sum(i => i.Quantity).Should().Be(items.Sum(i => i.Quantity));
        }

        // P1 · Туди й назад (з When): Add нового товару, потім Remove -> кошик як був.
        // Правило має сенс лише тоді, коли товару ще немає в кошику.
        [Property(Arbitrary = new[] { typeof(ShopArbitraries) })]
        public Property Add_then_remove_restores_cart_when_product_is_new(Product[] basket, Product extra, int q)
        {
            bool applicable = basket.All(p => p.Id != extra.Id);
            bool ok = true;
            if (applicable)
            {
                var cart = Fill(basket);
                decimal totalBefore = cart.TotalPrice();
                var idsBefore = cart.Items.Select(i => i.Product.Id).OrderBy(id => id).ToList();

                cart.Add(extra, q);
                cart.Remove(extra.Id);

                ok = cart.TotalPrice() == totalBefore
                     && cart.Items.Select(i => i.Product.Id).OrderBy(id => id).SequenceEqual(idsBefore);
            }
            return ok.When(applicable);
        }

        // P7 · Легко перевірити (з When): після Decrease(amount) кількість + amount = початкова.
        // Правило має сенс лише тоді, коли amount менший за кількість у кошику.
        [Property(Arbitrary = new[] { typeof(ShopArbitraries) })]
        public Property Decrease_reduces_quantity_when_amount_less_than_quantity(CartItem item, int amount)
        {
            bool applicable = amount < item.Quantity;
            bool ok = true;
            if (applicable)
            {
                var cart = new ShoppingCart();
                cart.Add(item.Product, item.Quantity);

                cart.Decrease(item.Product.Id, amount);

                ok = QuantityOf(cart, item.Product.Id) + amount == item.Quantity;
            }
            return ok.When(applicable);
        }

        // P2 · Інваріант-обмеження (тест винятку, з When): Remove товару, якого
        // немає в кошику, кидає InvalidOperationException, кошик не змінюється.
        [Property(Arbitrary = new[] { typeof(ShopArbitraries) })]
        public Property Remove_missing_product_throws_when_not_in_cart(Product[] basket, Product missing)
        {
            bool applicable = basket.All(p => p.Id != missing.Id);
            bool ok = true;
            if (applicable)
            {
                var cart = Fill(basket);
                int countBefore = cart.Items.Count;

                Action act = () => cart.Remove(missing.Id);

                act.Should().Throw<InvalidOperationException>();
                ok = cart.Items.Count == countBefore;
            }
            return ok.When(applicable);
        }

        // P8 · Без винятків: Add будь-яких валідних товарів і кількостей (зокрема повторних Id)
        // та підрахунок вартості не кидають виняток.
        [Property(Arbitrary = new[] { typeof(ShopArbitraries) })]
        public void Adding_valid_items_never_throws(CartItem[] items)
        {
            var cart = new ShoppingCart();

            Action act = () =>
            {
                foreach (var item in items)
                    cart.Add(item.Product, item.Quantity);
                cart.TotalPrice();
            };

            act.Should().NotThrow();
        }
    }
}
