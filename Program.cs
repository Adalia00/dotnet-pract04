using System.Diagnostics;
using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;

// === Дані варіанта ===

// Пропозиція магазину
record Offer(string Shop, string Product, string Category, decimal Price, bool InStock);

// Позиція зі списку бажань покупця
record WishItem(string Product, decimal MaxPrice);

// Рядок звіту: найдешевша наявна пропозиція товару (Shop і Price = null, якщо товару немає в наявності)
record CheapestRow(string Product, string Category, string? Shop, decimal? Price);

class Program
{
    // Категорії
    const string Laptops = "Ноутбуки";
    const string Smartphones = "Смартфони";
    const string Accessories = "Аксесуари";

    // Магазини
    const string ShopTechno = "ТехноМаркет";
    const string ShopCyfra = "ЦифраПлюс";
    const string ShopElectro = "Електросвіт";

    // Товари
    const string Lenovo = "Lenovo IdeaPad 3";
    const string Asus = "ASUS VivoBook 15";
    const string Acer = "Acer Aspire 5";
    const string Galaxy = "Samsung Galaxy A55";
    const string Redmi = "Xiaomi Redmi Note 13";
    const string IPhone = "Apple iPhone 15";
    const string Mouse = "Миша Logitech M185";
    const string Headphones = "Навушники JBL Tune 510BT";
    const string PowerBank = "Павербанк Xiaomi 20000";

    const string ReportFileName = "report.json";

    // Завантажені пропозиції (порожньо, доки користувач не виконає пункт 2 або 3)
    static List<Offer> _offers = new();

    // Список бажань покупця — заповнений у коді
    static readonly List<WishItem> _wishes = new()
    {
        new(Lenovo, 21500m),
        new(Galaxy, 18000m),
        new(Redmi, 8500m),      // найнижча наявна ціна вища за бажану → пропозицій немає
        new(Acer, 20000m),      // товару немає в наявності ніде → пропозицій немає
        new(Headphones, 1700m),
    };

    // Налаштування JSON: відступи та читабельна кирилиця (без \uXXXX)
    static readonly JsonSerializerOptions _jsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All)
    };

    static async Task Main()
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        Console.InputEncoding = System.Text.Encoding.UTF8;

        bool isRunning = true;

        while (isRunning)
        {
            Console.WriteLine("\n=== Порівняння цін в інтернет-магазинах ===");
            Console.WriteLine("1. Вихід");
            Console.WriteLine("2. Завантажити пропозиції (одночасно)");
            Console.WriteLine("3. Завантажити пропозиції (послідовно)");
            Console.WriteLine("4. Найдешевша пропозиція кожного товару");
            Console.WriteLine("5. Статистика за категоріями");
            Console.WriteLine("6. Пошук у ціновому діапазоні");
            Console.WriteLine("7. Список бажань");
            Console.WriteLine("8. Зберегти звіт у JSON-файл");
            Console.WriteLine("9. Товари, що є в усіх магазинах");

            int choice = ReadInt("Ваш вибір: ", 1, 9);

            isRunning = choice switch
            {
                1 => false,
                2 => await HandleLoadAsync(parallel: true),
                3 => await HandleLoadAsync(parallel: false),
                4 => HandleCheapest(),
                5 => HandleCategoryStats(),
                6 => HandlePriceRange(),
                7 => HandleWishList(),
                8 => await HandleSaveReportAsync(),
                9 => HandleInAllShops(),
                _ => true // недосяжно: ReadInt уже обмежив ввід діапазоном 1-9
            };
        }

        Console.WriteLine("Роботу завершено.");
    }

    // === Асинхронні «джерела даних» (імітація звернення до сервера магазину) ===

    static async Task<List<Offer>> LoadTechnoMarketAsync()
    {
        await Task.Delay(2000);

        return new List<Offer>
        {
            new(ShopTechno, Lenovo, Laptops, 21999m, true),
            new(ShopTechno, Asus, Laptops, 23499m, true),
            new(ShopTechno, Acer, Laptops, 19999m, false),
            new(ShopTechno, Galaxy, Smartphones, 18499m, true),
            new(ShopTechno, Redmi, Smartphones, 8999m, true),
            new(ShopTechno, IPhone, Smartphones, 32999m, false),
            new(ShopTechno, Mouse, Accessories, 449m, true),
            new(ShopTechno, Headphones, Accessories, 1699m, true),
            new(ShopTechno, PowerBank, Accessories, 1199m, true),
        };
    }

    static async Task<List<Offer>> LoadCyfraPlusAsync()
    {
        await Task.Delay(1500);

        return new List<Offer>
        {
            new(ShopCyfra, Lenovo, Laptops, 21499m, true),
            new(ShopCyfra, Asus, Laptops, 22999m, false),
            new(ShopCyfra, Acer, Laptops, 20499m, false),
            new(ShopCyfra, Galaxy, Smartphones, 17999m, true),
            new(ShopCyfra, IPhone, Smartphones, 33499m, true),
            new(ShopCyfra, Mouse, Accessories, 429m, true),
            new(ShopCyfra, Headphones, Accessories, 1649m, true),
            new(ShopCyfra, PowerBank, Accessories, 1149m, true),
        };
    }

    static async Task<List<Offer>> LoadElectroSvitAsync()
    {
        await Task.Delay(1000);

        return new List<Offer>
        {
            new(ShopElectro, Lenovo, Laptops, 21899m, true),
            new(ShopElectro, Asus, Laptops, 22799m, true),
            new(ShopElectro, Acer, Laptops, 19799m, false),
            new(ShopElectro, Galaxy, Smartphones, 18299m, true),
            new(ShopElectro, Redmi, Smartphones, 8799m, true),
            new(ShopElectro, IPhone, Smartphones, 32499m, true),
            new(ShopElectro, Mouse, Accessories, 469m, false),
            new(ShopElectro, Headphones, Accessories, 1749m, true),
            new(ShopElectro, PowerBank, Accessories, 1249m, true),
        };
    }

    // === Обробники пунктів меню (повертають true — цикл триває) ===

    static async Task<bool> HandleLoadAsync(bool parallel)
    {
        Console.WriteLine(parallel ? "Одночасне завантаження..." : "Послідовне завантаження...");

        var sw = Stopwatch.StartNew();
        List<Offer>[] parts;

        if (parallel)
        {
            // Усі три запити стартують одразу; чекаємо на найдовший (≈ 2 с)
            parts = await Task.WhenAll(LoadTechnoMarketAsync(), LoadCyfraPlusAsync(), LoadElectroSvitAsync());
        }
        else
        {
            // Кожен наступний запит стартує після завершення попереднього (≈ 4,5 с)
            parts = new[]
            {
                await LoadTechnoMarketAsync(),
                await LoadCyfraPlusAsync(),
                await LoadElectroSvitAsync()
            };
        }

        sw.Stop();

        // SelectMany «склеює» списки з усіх магазинів в один
        _offers = parts.SelectMany(p => p).ToList();

        foreach (var shop in _offers.GroupBy(o => o.Shop))
        {
            Console.WriteLine($"  {shop.Key}: {shop.Count()} пропозицій");
        }

        Console.WriteLine($"Усього пропозицій: {_offers.Count}. Час виконання: {sw.ElapsedMilliseconds} мс.");
        return true;
    }

    // Пункт 4: найдешевша наявна пропозиція кожного товару
    static bool HandleCheapest()
    {
        if (!HasData())
        {
            return true;
        }

        Console.WriteLine("\n--- Найдешевша пропозиція кожного товару (лише наявні) ---");

        foreach (CheapestRow row in BuildCheapestRows())
        {
            if (row.Shop is null || row.Price is null)
            {
                Console.WriteLine($"{row.Category,-10} {row.Product,-28} немає в наявності");
            }
            else
            {
                Console.WriteLine($"{row.Category,-10} {row.Product,-28} {FormatMoney(row.Price.Value),12}  ({row.Shop})");
            }
        }

        return true;
    }

    // Пункт 5: статистика за категоріями
    static bool HandleCategoryStats()
    {
        if (!HasData())
        {
            return true;
        }

        var stats = _offers
            .GroupBy(o => o.Category)
            .Select(g => new
            {
                Category = g.Key,
                Count = g.Count(),
                InStock = g.Count(o => o.InStock),
                Min = g.Min(o => o.Price),
                Avg = g.Average(o => o.Price),
                Max = g.Max(o => o.Price)
            })
            .OrderBy(s => s.Category);

        Console.WriteLine("\n--- Статистика за категоріями (усі пропозиції) ---");

        foreach (var s in stats)
        {
            Console.WriteLine($"{s.Category}: пропозицій {s.Count} (наявних {s.InStock}), " +
                              $"мін. {FormatMoney(s.Min)}, сер. {FormatMoney(s.Avg)}, макс. {FormatMoney(s.Max)}");
        }

        return true;
    }

    // Пункт 6: наявні пропозиції у цінових межах
    static bool HandlePriceRange()
    {
        if (!HasData())
        {
            return true;
        }

        decimal min = ReadDecimal("Мінімальна ціна, грн: ");
        decimal max = ReadDecimal("Максимальна ціна, грн: ");

        if (min > max)
        {
            Console.WriteLine("Мінімальна ціна не може бути більшою за максимальну.");
            return true;
        }

        var found = _offers
            .Where(o => o.InStock && o.Price >= min && o.Price <= max)
            .OrderBy(o => o.Price)
            .ThenBy(o => o.Shop)
            .Select(o => new { o.Product, o.Shop, o.Price })
            .ToList();

        if (!found.Any())
        {
            Console.WriteLine("Наявних пропозицій у цьому діапазоні немає.");
            return true;
        }

        Console.WriteLine($"\n--- Наявні пропозиції від {FormatMoney(min)} до {FormatMoney(max)} ---");

        foreach (var f in found)
        {
            Console.WriteLine($"{FormatMoney(f.Price),12}  {f.Shop,-12} {f.Product}");
        }

        return true;
    }

    // Пункт 7: список бажань (Join за назвою товару)
    static bool HandleWishList()
    {
        if (!HasData())
        {
            return true;
        }

        // Query-синтаксис з join: пропозиції, що підходять під бажання покупця
        var matches =
            (from w in _wishes
             join o in _offers on w.Product equals o.Product
             where o.InStock && o.Price <= w.MaxPrice
             orderby w.Product, o.Price
             select new { w.Product, o.Shop, o.Price })
            .ToList();

        Console.WriteLine("\n--- Список бажань ---");

        foreach (WishItem wish in _wishes)
        {
            Console.WriteLine($"\n{wish.Product} (до {FormatMoney(wish.MaxPrice)}):");

            var forWish = matches.Where(m => m.Product == wish.Product).ToList();

            if (!forWish.Any())
            {
                Console.WriteLine("  немає наявних пропозицій у межах бажаної ціни.");
                continue;
            }

            foreach (var m in forWish)
            {
                Console.WriteLine($"  {FormatMoney(m.Price),12}  {m.Shop}");
            }
        }

        return true;
    }

    // Пункт 8: асинхронне збереження звіту
    static async Task<bool> HandleSaveReportAsync()
    {
        if (!HasData())
        {
            return true;
        }

        // Проєкція в анонімний тип: імена властивостей стають ключами JSON
        var report = BuildCheapestRows()
            .Select(r => new
            {
                r.Product,
                r.Category,
                Status = r.Shop is null ? "немає в наявності" : "в наявності",
                r.Shop,
                r.Price
            })
            .ToList();

        string json = JsonSerializer.Serialize(report, _jsonOptions);

        try
        {
            await File.WriteAllTextAsync(ReportFileName, json);
            Console.WriteLine($"Звіт збережено: {Path.GetFullPath(ReportFileName)}");
        }
        catch (IOException ex)
        {
            Console.WriteLine($"Не вдалося зберегти звіт: {ex.Message}");
        }
        catch (UnauthorizedAccessException ex)
        {
            Console.WriteLine($"Немає доступу до файлу: {ex.Message}");
        }

        return true;
    }

    // Пункт 9 (за бажанням): товари, які є в кожному з магазинів
    static bool HandleInAllShops()
    {
        if (!HasData())
        {
            return true;
        }

        int shopCount = _offers.Select(o => o.Shop).Distinct().Count();

        var inAll = _offers
            .GroupBy(o => o.Product)
            .Where(g => g.Select(o => o.Shop).Distinct().Count() == shopCount)
            .Select(g => g.Key)
            .OrderBy(name => name)
            .ToList();

        Console.WriteLine($"\n--- Товари, що є в усіх {shopCount} магазинах (незалежно від наявності) ---");

        foreach (string name in inAll)
        {
            Console.WriteLine($"- {name}");
        }

        return true;
    }

    // === Допоміжні методи ===

    // Найдешевша наявна пропозиція кожного товару; товар без наявних пропозицій теж потрапляє у звіт
    static List<CheapestRow> BuildCheapestRows()
    {
        return _offers
            .GroupBy(o => o.Product)
            .Select(g =>
            {
                // MinBy на порожній послідовності повертає null, тому спершу перевіряємо Any
                Offer? best = g.Any(o => o.InStock)
                    ? g.Where(o => o.InStock).MinBy(o => o.Price)
                    : null;

                return new CheapestRow(g.Key, g.First().Category, best?.Shop, best?.Price);
            })
            .OrderBy(r => r.Category)
            .ThenBy(r => r.Product)
            .ToList();
    }

    static bool HasData()
    {
        if (_offers.Count > 0)
        {
            return true;
        }

        Console.WriteLine("Немає даних. Спочатку завантажте пропозиції (пункт 2 або 3).");
        return false;
    }

    static string FormatMoney(decimal value) => $"{value:F2} грн";

    // Невід'ємне число; приймає і крапку, і кому як десятковий роздільник
    static decimal ReadDecimal(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            string? input = Console.ReadLine()?.Trim().Replace(',', '.');

            if (decimal.TryParse(input, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal value)
                && value >= 0)
            {
                return value;
            }

            Console.WriteLine("Некоректне значення. Введіть невід'ємне число (наприклад, 1500 або 199.90).");
        }
    }

    static int ReadInt(string prompt, int min = int.MinValue, int max = int.MaxValue)
    {
        while (true)
        {
            Console.Write(prompt);
            string? input = Console.ReadLine();

            if (int.TryParse(input, out int value) && value >= min && value <= max)
            {
                return value;
            }

            Console.WriteLine($"Некоректне значення. Введіть ціле число від {min} до {max}.");
        }
    }
}