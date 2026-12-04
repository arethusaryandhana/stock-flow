using Microsoft.EntityFrameworkCore;
using StockFlow.Application.Abstractions.Services;
using StockFlow.Core;
using StockFlow.Infrastructure;

namespace StockFlow.WebAPI;

/// <summary>
/// Fills an empty database with a believable wholesale business: catalog, partners, and two months
/// of purchasing and sales history whose stock movements add up to each product's stock on hand.
/// Runs only when <c>SeedData:Demo</c> is enabled and the catalog is still empty.
/// </summary>
public static class DemoSeedData
{
    public const string AdminEmail = "admin@stockflow.local";
    public const string ManagerEmail = "manager@stockflow.local";
    public const string StaffEmail = "staff@stockflow.local";
    public const string Password = "StockFlow123!";

    private sealed record DemoProduct(
        string Sku,
        string Name,
        string Category,
        string Unit,
        decimal PurchasePrice,
        decimal SellingPrice,
        decimal ReorderLevel,
        decimal OpeningStock,
        int MaxPerOrder,
        int Supplier);

    private static readonly (string Name, string Description)[] Categories =
    [
        ("Beras dan Tepung", "Beras, tepung terigu, dan tepung beras"),
        ("Minyak dan Gula", "Minyak goreng, gula pasir, dan gula merah"),
        ("Makanan Kering", "Mi instan, kerupuk, dan makanan kaleng"),
        ("Minuman", "Kopi, teh, air mineral, dan susu"),
        ("Bumbu Dapur", "Garam, kecap, saus, dan telur"),
        ("Rumah Tangga", "Sabun, deterjen, tisu, dan perawatan diri")
    ];

    private static readonly (string Code, string Name, string Email, string Phone, string Address)[] Suppliers =
    [
        ("SUP-001", "PT Pangan Sentosa", "order@pangansentosa.example", "031-555-0101", "Jl. Gudang Raya No. 8, Surabaya"),
        ("SUP-002", "CV Minyak Makmur", "sales@minyakmakmur.example", "031-555-0102", "Jl. Industri Barat No. 21, Sidoarjo"),
        ("SUP-003", "UD Aneka Pangan", "halo@anekapangan.example", "031-555-0103", "Jl. Pasar Besar No. 45, Surabaya"),
        ("SUP-004", "PT Segar Minum Indonesia", "order@segarminum.example", "031-555-0104", "Jl. Rungkut Industri No. 3, Surabaya"),
        ("SUP-005", "CV Bumbu Nusantara", "admin@bumbunusantara.example", "0341-555-0105", "Jl. Raya Lawang No. 17, Malang"),
        ("SUP-006", "PT Rumah Bersih", "cs@rumahbersih.example", "031-555-0106", "Jl. Berbek Industri No. 9, Sidoarjo")
    ];

    private static readonly (string Code, string Name, string Email, string Phone, string Address)[] Customers =
    [
        ("CUS-001", "Toko Berkah Jaya", "berkahjaya@toko.example", "0812-0000-1001", "Jl. Ketintang No. 5, Surabaya"),
        ("CUS-002", "Warung Bu Sri", "warungbusri@toko.example", "0812-0000-1002", "Jl. Wonokromo Gg. 3 No. 2, Surabaya"),
        ("CUS-003", "Minimarket Sinar Pagi", "sinarpagi@toko.example", "0812-0000-1003", "Jl. Raya Darmo No. 88, Surabaya"),
        ("CUS-004", "Toko Makmur Sentosa", "makmursentosa@toko.example", "0812-0000-1004", "Jl. Raya Waru No. 12, Sidoarjo"),
        ("CUS-005", "Kantin Sekolah Harapan", "kantinharapan@toko.example", "0812-0000-1005", "Jl. Pendidikan No. 1, Surabaya"),
        ("CUS-006", "Catering Dapur Ibu", "dapuribu@toko.example", "0812-0000-1006", "Jl. Manyar Kertoarjo No. 30, Surabaya"),
        ("CUS-007", "Toko Sembako Lancar", "lancar@toko.example", "0812-0000-1007", "Jl. Raya Gresik No. 64, Gresik")
    ];

    private static readonly DemoProduct[] Products =
    [
        new("BRS-001", "Beras Premium 5 kg", "Beras dan Tepung", "karung", 62000, 68500, 20, 90, 8, 0),
        new("BRS-002", "Beras Medium 25 kg", "Beras dan Tepung", "karung", 285000, 305000, 8, 26, 3, 0),
        new("TPG-001", "Tepung Terigu 1 kg", "Beras dan Tepung", "pcs", 11500, 13000, 40, 150, 15, 0),
        new("TPG-002", "Tepung Beras 500 g", "Beras dan Tepung", "pcs", 6500, 7800, 30, 70, 10, 0),
        new("MYK-001", "Minyak Goreng 2 L", "Minyak dan Gula", "pcs", 32000, 35500, 30, 120, 12, 1),
        new("MYK-002", "Minyak Goreng 1 L", "Minyak dan Gula", "pcs", 16500, 18000, 30, 90, 10, 1),
        new("GLA-001", "Gula Pasir 1 kg", "Minyak dan Gula", "pcs", 15500, 17500, 40, 150, 15, 1),
        new("GLA-002", "Gula Merah 500 g", "Minyak dan Gula", "pcs", 9000, 11000, 15, 45, 6, 4),
        new("MIE-001", "Mi Instan Goreng isi 40", "Makanan Kering", "dus", 105000, 115000, 10, 48, 4, 2),
        new("MIE-002", "Mi Instan Kuah isi 40", "Makanan Kering", "dus", 98000, 108000, 10, 42, 4, 2),
        new("KRP-001", "Kerupuk Udang 250 g", "Makanan Kering", "pcs", 14000, 17000, 20, 50, 6, 2),
        new("SRD-001", "Sarden Kaleng 425 g", "Makanan Kering", "kaleng", 21000, 24000, 24, 60, 8, 2),
        new("KOP-001", "Kopi Bubuk 200 g", "Minuman", "pcs", 18000, 21500, 20, 55, 6, 3),
        new("TEH-001", "Teh Celup isi 25", "Minuman", "kotak", 6000, 7500, 30, 110, 12, 3),
        new("AIR-001", "Air Mineral 600 ml isi 24", "Minuman", "dus", 38000, 43000, 15, 60, 6, 3),
        new("SKM-001", "Susu Kental Manis 370 g", "Minuman", "kaleng", 11000, 12800, 36, 96, 12, 3),
        new("GRM-001", "Garam Beryodium 250 g", "Bumbu Dapur", "pcs", 2500, 3500, 50, 200, 20, 4),
        new("KCP-001", "Kecap Manis 520 ml", "Bumbu Dapur", "botol", 19000, 22000, 24, 60, 6, 4),
        new("SAS-001", "Saus Sambal 340 ml", "Bumbu Dapur", "botol", 10500, 12500, 24, 50, 6, 4),
        new("TLR-001", "Telur Ayam 15 kg", "Bumbu Dapur", "peti", 390000, 420000, 3, 10, 2, 4),
        new("SBN-001", "Sabun Cuci Piring 800 ml", "Rumah Tangga", "pcs", 13500, 16000, 24, 60, 6, 5),
        new("DTG-001", "Deterjen Bubuk 1,8 kg", "Rumah Tangga", "pcs", 38000, 43500, 15, 45, 4, 5),
        new("TSU-001", "Tisu Wajah 250 lembar", "Rumah Tangga", "pcs", 12000, 14500, 20, 50, 6, 5),
        new("SMP-001", "Sampo Sachet isi 12", "Rumah Tangga", "renteng", 9500, 11500, 30, 80, 10, 5)
    ];

    /// <summary>Restocks received during the history: days before today, supplier, (SKU, quantity).</summary>
    private static readonly (int Day, int Supplier, (string Sku, int Quantity)[] Items)[] ReceivedPurchases =
    [
        (-47, 0, [("BRS-001", 40), ("TPG-001", 80), ("BRS-002", 10)]),
        (-41, 1, [("MYK-001", 60), ("MYK-002", 40), ("GLA-001", 80)]),
        (-34, 2, [("MIE-001", 20), ("MIE-002", 20), ("KRP-001", 20)]),
        (-27, 3, [("TEH-001", 50), ("AIR-001", 30), ("SKM-001", 48)]),
        (-22, 5, [("SBN-001", 30), ("DTG-001", 20), ("SMP-001", 40)]),
        (-16, 0, [("BRS-001", 50), ("TPG-001", 60), ("TPG-002", 30)]),
        (-12, 4, [("GRM-001", 100), ("KCP-001", 24), ("SAS-001", 24)]),
        (-6, 1, [("MYK-001", 60), ("GLA-001", 60)])
    ];

    public static async Task RunAsync(
        StockFlowDbContext db,
        IPasswordService passwords,
        IReadOnlyDictionary<string, Role> roles,
        DateTime now)
    {
        var admin = await EnsureUserAsync(db, passwords, AdminEmail, "Rina Admin", roles["Admin"]);
        var manager = await EnsureUserAsync(db, passwords, ManagerEmail, "Budi Manajer", roles["Manager"]);
        var staff = await EnsureUserAsync(db, passwords, StaffEmail, "Sari Gudang", roles["Staff"]);
        await db.SaveChangesAsync();

        if (await db.ProductsSet.AnyAsync())
            return;

        await SeedCompanyProfileAsync(db, now);

        var categories = Categories.ToDictionary(
            category => category.Name,
            category => new Category
            {
                Name = category.Name,
                Description = category.Description,
                CreatedById = admin.Id,
                CreatedAt = now.AddDays(-62)
            });
        db.CategoriesSet.AddRange(categories.Values);

        var suppliers = Suppliers.Select(supplier => new Supplier
        {
            Code = supplier.Code,
            Name = supplier.Name,
            Email = supplier.Email,
            Phone = supplier.Phone,
            Address = supplier.Address,
            CreatedById = admin.Id,
            CreatedAt = now.AddDays(-62)
        }).ToArray();
        db.SuppliersSet.AddRange(suppliers);

        var customers = Customers.Select(customer => new Customer
        {
            Code = customer.Code,
            Name = customer.Name,
            Email = customer.Email,
            Phone = customer.Phone,
            Address = customer.Address,
            CreatedById = admin.Id,
            CreatedAt = now.AddDays(-62)
        }).ToArray();
        db.CustomersSet.AddRange(customers);

        var products = Products.ToDictionary(
            product => product.Sku,
            product => new Product
            {
                Sku = product.Sku,
                Name = product.Name,
                Category = categories[product.Category],
                Unit = product.Unit,
                PurchasePrice = product.PurchasePrice,
                SellingPrice = product.SellingPrice,
                ReorderLevel = product.ReorderLevel,
                CreatedById = admin.Id,
                CreatedAt = now.AddDays(-62)
            });
        db.ProductsSet.AddRange(products.Values);

        var history = new DemoHistory(db, products, now);

        var openingAt = BusinessTime(now, -60, 1);
        foreach (var product in Products)
            history.Adjust(products[product.Sku], product.OpeningStock, "Saldo awal stock opname", staff.Id, openingAt);

        var receipts = ReceivedPurchases
            .Select(purchase => (At: BusinessTime(now, purchase.Day, 0), Purchase: purchase))
            .ToArray();
        var receiptIndex = 0;
        var random = new Random(20261201);

        for (var day = -45; day <= 0; day++)
        {
            while (receiptIndex < receipts.Length && receipts[receiptIndex].At <= BusinessTime(now, day, 0))
            {
                var (at, purchase) = receipts[receiptIndex++];
                history.ReceivedPurchase(
                    suppliers[purchase.Supplier], purchase.Items, manager.Id, admin.Id, staff.Id, at);
            }

            // Fewer orders on Sundays, so the history has a weekly rhythm.
            var orderCount = BusinessTime(now, day, 0).DayOfWeek == DayOfWeek.Sunday ? 1 : random.Next(2, 4);
            for (var order = 0; order < orderCount; order++)
            {
                var completedAt = day == 0
                    ? TodayBefore(now, orderCount - 1 - order)
                    : BusinessTime(now, day, 2 + order * 3 + random.Next(0, 2));
                var lineCount = random.Next(2, 5);
                var lines = Products
                    .OrderBy(_ => random.Next())
                    .Take(lineCount)
                    .Select(product => (product.Sku, Quantity: random.Next(1, product.MaxPerOrder + 1)))
                    .ToArray();
                history.CompletedSale(customers[random.Next(customers.Length)], lines, staff.Id, completedAt);
            }
        }

        history.OpenPurchase(
            suppliers[4], PurchaseOrderStatus.Approved, [("GLA-002", 30), ("KCP-001", 24), ("TLR-001", 6)],
            manager.Id, now.AddDays(-2), now.Date.AddDays(1), "Restok bumbu sebelum akhir bulan");
        history.OpenPurchase(
            suppliers[2], PurchaseOrderStatus.Submitted, [("SRD-001", 48), ("MIE-001", 15), ("MIE-002", 15)],
            manager.Id, now.AddDays(-1), now.Date.AddDays(4), "Menunggu persetujuan manajer");
        history.OpenPurchase(
            suppliers[3], PurchaseOrderStatus.Draft, [("KOP-001", 30), ("AIR-001", 20)],
            manager.Id, now.AddHours(-3), null, "Draf, cek harga terbaru dari supplier");
        history.OpenPurchase(
            suppliers[5], PurchaseOrderStatus.Cancelled, [("TSU-001", 40)],
            manager.Id, now.AddDays(-20), null, "Dibatalkan, supplier kehabisan stok");

        history.OpenSale(customers[2], SalesOrderStatus.Processing, [("BRS-001", 6), ("MYK-001", 10)], staff.Id, now.AddHours(-5));
        history.OpenSale(customers[5], SalesOrderStatus.Confirmed, [("TLR-001", 1), ("KCP-001", 4), ("GLA-001", 10)], staff.Id, now.AddHours(-2));
        history.OpenSale(customers[0], SalesOrderStatus.Draft, [("MIE-001", 2), ("TEH-001", 10)], staff.Id, now.AddMinutes(-30));
        history.OpenSale(customers[6], SalesOrderStatus.Cancelled, [("AIR-001", 5)], staff.Id, now.AddDays(-9));

        await db.SaveChangesAsync();
    }

    private static async Task<User> EnsureUserAsync(
        StockFlowDbContext db,
        IPasswordService passwords,
        string email,
        string fullName,
        Role role)
    {
        var user = await db.UsersSet.SingleOrDefaultAsync(existing => existing.Email == email);
        if (user is not null)
            return user;

        user = new User
        {
            Email = email,
            FullName = fullName,
            PasswordHash = passwords.Hash(Password),
            Role = role
        };
        db.UsersSet.Add(user);
        return user;
    }

    private static async Task SeedCompanyProfileAsync(StockFlowDbContext db, DateTime now)
    {
        var profile = await db.CompanyProfilesSet.SingleOrDefaultAsync(entity => entity.Id == CompanyProfile.DefaultId);
        if (profile is null)
        {
            profile = new CompanyProfile { Id = CompanyProfile.DefaultId, CreatedAt = now.AddDays(-62) };
            db.CompanyProfilesSet.Add(profile);
        }

        profile.Name = "CV Sumber Rejeki Grosir (Demo)";
        profile.Address = "Jl. Raya Contoh No. 12, Surabaya";
        profile.Email = "halo@sumberrejeki.example";
        profile.Phone = "031-555-0100";
        profile.Currency = "IDR";
    }

    /// <summary>A moment on a past day during Indonesian business hours (09:00 WIB = 02:00 UTC).</summary>
    private static DateTime BusinessTime(DateTime now, int day, int hoursAfterOpening) =>
        now.Date.AddDays(day).AddHours(2 + hoursAfterOpening);

    /// <summary>
    /// A moment earlier today, so today's sales show on the dashboard at any hour. A higher
    /// <paramref name="slotsBeforeLast"/> lies further in the past.
    /// </summary>
    private static DateTime TodayBefore(DateTime now, int slotsBeforeLast)
    {
        var at = now.AddMinutes(-(15 + slotsBeforeLast * 40));
        return at < now.Date ? now.Date : at;
    }

    private static string Number(string prefix, DateTime at) =>
        $"{prefix}-{at:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..12].ToUpperInvariant()}";

    private sealed class DemoHistory(StockFlowDbContext db, IReadOnlyDictionary<string, Product> products, DateTime now)
    {
        public void Adjust(Product product, decimal quantity, string reason, Guid userId, DateTime at)
        {
            var number = Number("ADJ", at);
            product.StockOnHand += quantity;
            db.StockAdjustments.Add(new StockAdjustment
            {
                Number = number,
                Product = product,
                QuantityDelta = quantity,
                Reason = reason,
                CreatedById = userId,
                CreatedAt = at
            });
            AddMovement(product, StockMovementType.AdjustmentIn, quantity, number, reason, userId, at);
        }

        public void ReceivedPurchase(
            Supplier supplier,
            (string Sku, int Quantity)[] items,
            Guid createdById,
            Guid approvedById,
            Guid receivedById,
            DateTime receivedAt)
        {
            var orderedAt = receivedAt.AddDays(-3);
            var order = NewPurchase(supplier, PurchaseOrderStatus.Received, items, createdById, orderedAt,
                receivedAt.Date, null);
            order.UpdatedById = approvedById;
            order.UpdatedAt = receivedAt;

            var receipt = new GoodsReceipt
            {
                Number = Number("GRN", receivedAt),
                PurchaseOrder = order,
                ReceivedAt = receivedAt,
                ReceivedById = receivedById,
                CreatedById = receivedById,
                CreatedAt = receivedAt
            };
            foreach (var (sku, quantity) in items)
            {
                var product = products[sku];
                product.StockOnHand += quantity;
                receipt.Items.Add(new GoodsReceiptItem { Product = product, Quantity = quantity, CreatedAt = receivedAt });
                AddMovement(product, StockMovementType.GoodsReceipt, quantity, receipt.Number,
                    $"Penerimaan {order.Number}", receivedById, receivedAt);
            }

            db.GoodsReceipts.Add(receipt);
        }

        public void OpenPurchase(
            Supplier supplier,
            PurchaseOrderStatus status,
            (string Sku, int Quantity)[] items,
            Guid createdById,
            DateTime orderedAt,
            DateTime? expectedDate,
            string notes) =>
            NewPurchase(supplier, status, items, createdById, orderedAt, expectedDate, notes);

        public void CompletedSale(Customer customer, (string Sku, int Quantity)[] lines, Guid userId, DateTime completedAt)
        {
            // Never sell more than the shelf holds: trim each line to the stock left at that moment.
            var available = lines
                .Select(line => (line.Sku, Quantity: Math.Min(line.Quantity, (int)products[line.Sku].StockOnHand)))
                .Where(line => line.Quantity > 0)
                .ToArray();
            if (available.Length == 0)
                return;

            var order = NewSale(customer, SalesOrderStatus.Completed, available, userId, completedAt.AddHours(-1));
            order.CompletedAt = completedAt;
            order.UpdatedById = userId;
            order.UpdatedAt = completedAt;
            foreach (var (sku, quantity) in available)
            {
                var product = products[sku];
                product.StockOnHand -= quantity;
                AddMovement(product, StockMovementType.Sale, quantity, order.Number,
                    $"Penjualan {order.Number}", userId, completedAt);
            }
        }

        public void OpenSale(
            Customer customer,
            SalesOrderStatus status,
            (string Sku, int Quantity)[] lines,
            Guid userId,
            DateTime orderedAt) =>
            NewSale(customer, status, lines, userId, orderedAt);

        private PurchaseOrder NewPurchase(
            Supplier supplier,
            PurchaseOrderStatus status,
            (string Sku, int Quantity)[] items,
            Guid createdById,
            DateTime orderedAt,
            DateTime? expectedDate,
            string? notes)
        {
            var order = new PurchaseOrder
            {
                Number = Number("PO", orderedAt),
                Supplier = supplier,
                Status = status,
                OrderDate = orderedAt,
                ExpectedDate = expectedDate,
                Notes = notes,
                CreatedById = createdById,
                CreatedAt = orderedAt
            };
            foreach (var (sku, quantity) in items)
            {
                var product = products[sku];
                order.Items.Add(new PurchaseOrderItem
                {
                    Product = product,
                    Quantity = quantity,
                    UnitPrice = product.PurchasePrice,
                    CreatedAt = orderedAt
                });
            }

            db.PurchaseOrders.Add(order);
            return order;
        }

        private SalesOrder NewSale(
            Customer customer,
            SalesOrderStatus status,
            (string Sku, int Quantity)[] lines,
            Guid userId,
            DateTime orderedAt)
        {
            var order = new SalesOrder
            {
                Number = Number("SO", orderedAt),
                Customer = customer,
                Status = status,
                OrderDate = orderedAt,
                CreatedById = userId,
                CreatedAt = orderedAt
            };
            foreach (var (sku, quantity) in lines)
            {
                var product = products[sku];
                order.Items.Add(new SalesOrderItem
                {
                    Product = product,
                    Quantity = quantity,
                    UnitPrice = product.SellingPrice,
                    CreatedAt = orderedAt
                });
            }

            db.SalesOrders.Add(order);
            return order;
        }

        private void AddMovement(
            Product product,
            StockMovementType type,
            decimal quantity,
            string reference,
            string reason,
            Guid userId,
            DateTime at)
        {
            product.UpdatedAt = at > now ? now : at;
            db.StockMovements.Add(new StockMovement
            {
                Product = product,
                Type = type,
                Quantity = quantity,
                BalanceAfter = product.StockOnHand,
                ReferenceNumber = reference,
                Reason = reason,
                CreatedById = userId,
                CreatedAt = at
            });
        }
    }
}
