using FsCheck;
using FsCheck.Fluent;
using Shopping_Cart_System.Domain;
using System;

namespace Shopping_Cart_System.Tests.Arbitraries
{
    // Зразки з проєкту лекції: FuelTankGen (залежні значення), VehicleGen (генератор з генератора).
    // Кошик (ShoppingCart) генератора не потребує: створюємо new ShoppingCart() у тесті й додаємо
    // товари з масиву Product[] / CartItem[], який FsCheck будує сам, як Vehicle[] у тестах автопарку.
    public static class ShopArbitraries
    {
        // Непорожній рядок для Id: невеликий набір "P1".."P30" робить повтори Id частими,
        // що потрібно для перевірки повторного Add (гілка Increase у ShoppingCart.Add).
        private static Gen<string> ProductId()
        {
            return Gen.Choose(1, 30).Select(n => $"P{n}");
        }

        // Непорожня назва товару.
        private static Gen<string> NonEmptyAlphaString()
        {
            return Gen.Elements("Apple", "Milk", "Bread", "Cheese", "Coffee", "Tea", "Laptop", "Phone");
        }

        // Ціна в копійках 0..100000 -> 0.00..1000.00 грн. Граничні значення 0 і 0.01
        // додано окремими генераторами, щоб вони траплялися часто, а не випадково.
        private static Gen<decimal> Price()
        {
            return Gen.OneOf(
                Gen.Constant(0m),
                Gen.Constant(0.01m),
                Gen.Choose(0, 100_000).Select(c => c / 100m));
        }

        // Product: Id і Name - непорожні, Price >= 0.
        public static Arbitrary<Product> Product()
        {
            var gen = from id in ProductId()
                      from name in NonEmptyAlphaString()
                      from price in Price()
                      select new Product(id, name, price);
            return Arb.From(gen);
        }

        // Кількість для конструктора CartItem, Add та Increase: завжди >= 1.
        // Граничне значення 1 (мінімальна допустима кількість) генерується окремо й часто.
        public static Arbitrary<int> Quantity()
        {
            var gen = Gen.OneOf(
                Gen.Constant(1),
                Gen.Choose(1, 100));
            return Arb.From(gen);
        }

        // CartItem = Product + кількість (як VehicleGen будується з FuelTankGen):
        // беремо Product().Generator і Quantity().Generator, тож конструктор ніколи не кидає виняток.
        public static Arbitrary<CartItem> CartItem()
        {
            var gen = from product in Product().Generator
                      from quantity in Quantity().Generator
                      select new CartItem(product, quantity);
            return Arb.From(gen);
        }
    }
}
