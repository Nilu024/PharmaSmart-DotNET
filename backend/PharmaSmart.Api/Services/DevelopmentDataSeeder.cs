using Microsoft.EntityFrameworkCore;
using PharmaSmart.Api.Data;
using PharmaSmart.Api.Models;

namespace PharmaSmart.Api.Services;

public static class DevelopmentDataSeeder
{
    private static readonly DemoMedicine[] Medicines =
    [
        new("DEMO-MED-001", "Demo Paracetamol 500 mg Tablet", "Paracetamol", "500 mg", "Tablet", "OTC", false, "Pain relief", "Demo Northstar Labs", "Paracetamol", 500, "mg", 5, "Tablet", "Strip", 2.5m, 22, 0.7m, 25, 40, 160, true),
        new("DEMO-MED-002", "Demo Ibuprofen 200 mg Tablet", "Ibuprofen", "200 mg", "Tablet", "OTC", false, "Pain relief", "Demo Northstar Labs", "Ibuprofen", 200, "mg", 5, "Tablet", "Strip", 3, 27, 0.9m, 30, 30, 120, false),
        new("DEMO-MED-003", "Demo Cetirizine 10 mg Tablet", "Cetirizine", "10 mg", "Tablet", "OTC", false, "Allergy care", "Demo Harbor Health", "Cetirizine", 10, "mg", 5, "Tablet", "Strip", 2, 18, 0.65m, 20, 40, 28, false),
        new("DEMO-MED-004", "Demo Loratadine 10 mg Tablet", "Loratadine", "10 mg", "Tablet", "OTC", false, "Allergy care", "Demo Harbor Health", "Loratadine", 10, "mg", 5, "Tablet", "Strip", 3.5m, 32, 1.1m, 35, 30, 130, true),
        new("DEMO-MED-005", "Demo Omeprazole 20 mg Capsule", "Omeprazole", "20 mg", "Capsule", "OTC", false, "Digestive care", "Demo Cedar Pharma", "Omeprazole", 20, "mg", 5, "Capsule", "Strip", 4, 36, 1.3m, 40, 30, 120, false),
        new("DEMO-MED-006", "Demo Oral Rehydration Salts Sachet", "Oral Rehydration Salts", "20.5 g", "Powder", "OTC", false, "Digestive care", "Demo Cedar Pharma", "Oral Rehydration Salts", 20.5m, "g", 5, "Pack", "Box", 18, 165, 11, 180, 20, 100, false),
        new("DEMO-MED-007", "Demo Vitamin C 500 mg Tablet", "Ascorbic Acid", "500 mg", "Tablet", "OTC", false, "Wellness", "Demo Brightwell Labs", "Ascorbic Acid", 500, "mg", 5, "Tablet", "Strip", 2, 18, 0.8m, 20, 35, 140, true),
        new("DEMO-MED-008", "Demo Zinc 20 mg Tablet", "Zinc", "20 mg", "Tablet", "OTC", false, "Wellness", "Demo Brightwell Labs", "Zinc", 20, "mg", 5, "Tablet", "Strip", 2, 18, 0.75m, 20, 40, 32, false),
        new("DEMO-MED-009", "Demo Metformin 500 mg Tablet", "Metformin", "500 mg", "Tablet", "H", true, "Cardiovascular care", "Demo Cedar Pharma", "Metformin", 500, "mg", 5, "Tablet", "Strip", 3, 27, 1, 30, 40, 140, false),
        new("DEMO-MED-010", "Demo Amlodipine 5 mg Tablet", "Amlodipine", "5 mg", "Tablet", "H", true, "Cardiovascular care", "Demo Brightwell Labs", "Amlodipine", 5, "mg", 5, "Tablet", "Strip", 2.5m, 22, 0.85m, 25, 40, 130, false),
        new("DEMO-MED-011", "Demo Amoxicillin 500 mg Capsule", "Amoxicillin", "500 mg", "Capsule", "H", true, "Anti-infective", "Demo Northstar Labs", "Amoxicillin", 500, "mg", 5, "Capsule", "Strip", 5, 45, 1.8m, 50, 30, 120, false),
        new("DEMO-MED-012", "Demo Azithromycin 250 mg Tablet", "Azithromycin", "250 mg", "Tablet", "H", true, "Anti-infective", "Demo Harbor Health", "Azithromycin", 250, "mg", 5, "Tablet", "Strip", 8, 72, 3, 80, 30, 120, false)
    ];

    private static readonly string[] SupplierNames =
    [
        "Demo North Distribution", "Demo Community Wholesale", "Demo Health Supply",
        "Demo Regional Pharma", "Demo Medical Traders"
    ];

    public static async Task<bool> SeedIfMissingAsync(
        AppDbContext db,
        long adminId,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        if (await db.Medicines.AnyAsync(medicine => medicine.ProductCode == "DEMO-MED-001", cancellationToken))
        {
            await transaction.CommitAsync(cancellationToken);
            return false;
        }

        var categoryNames = Medicines.Select(medicine => medicine.Category).Distinct().ToArray();
        var categories = new Dictionary<string, MedicineCategory>();
        foreach (var name in categoryNames)
        {
            var category = await db.MedicineCategories.SingleOrDefaultAsync(item => item.Name == name, cancellationToken);
            if (category is null)
            {
                category = new MedicineCategory
                {
                    Name = name,
                    Description = "Development demo category"
                };
                db.MedicineCategories.Add(category);
            }
            categories.Add(name, category);
        }

        var manufacturerNames = Medicines.Select(medicine => medicine.Manufacturer).Distinct().ToArray();
        var manufacturers = new Dictionary<string, Manufacturer>();
        foreach (var name in manufacturerNames)
        {
            var manufacturer = await db.Manufacturers.SingleOrDefaultAsync(item => item.Name == name, cancellationToken);
            if (manufacturer is null)
            {
                manufacturer = new Manufacturer
                {
                    Name = name,
                    ContactPerson = "Demo Contact",
                    Email = "demo@example.invalid",
                    Address = "Development sample data only",
                    IsActive = true
                };
                db.Manufacturers.Add(manufacturer);
            }
            manufacturers.Add(name, manufacturer);
        }

        var ingredientNames = Medicines.Select(medicine => medicine.Ingredient).Distinct().ToArray();
        var ingredients = new Dictionary<string, ActiveIngredient>();
        foreach (var name in ingredientNames)
        {
            var ingredient = await db.ActiveIngredients.SingleOrDefaultAsync(item => item.Name == name, cancellationToken);
            if (ingredient is null)
            {
                ingredient = new ActiveIngredient
                {
                    Name = name,
                    StandardName = name,
                    Description = "Development sample ingredient"
                };
                db.ActiveIngredients.Add(ingredient);
            }
            ingredients.Add(name, ingredient);
        }

        var unitNames = Medicines.SelectMany(medicine => new[] { medicine.BaseUnit, medicine.PackUnit }).Distinct().ToArray();
        var units = new Dictionary<string, MedicineUnit>();
        foreach (var name in unitNames)
        {
            var unit = await db.MedicineUnits.SingleOrDefaultAsync(item => item.Name == name, cancellationToken);
            if (unit is null)
            {
                unit = new MedicineUnit
                {
                    Name = name,
                    Abbreviation = name switch
                    {
                        "Tablet" => "tab",
                        "Capsule" => "cap",
                        "Strip" => "strip",
                        "Box" => "box",
                        "Pack" => "pack",
                        _ => name[..Math.Min(name.Length, 10)].ToLowerInvariant()
                    },
                    IsActive = true
                };
                db.MedicineUnits.Add(unit);
            }
            units.Add(name, unit);
        }

        await db.SaveChangesAsync(cancellationToken);

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var medicinesByCode = new Dictionary<string, Medicine>();
        foreach (var seed in Medicines)
        {
            var medicine = new Medicine
            {
                Name = seed.Name,
                GenericName = seed.GenericName,
                BrandName = $"Demo {seed.GenericName}",
                CategoryId = categories[seed.Category].Id,
                ManufacturerId = manufacturers[seed.Manufacturer].Id,
                Strength = seed.Strength,
                DosageForm = seed.DosageForm,
                Schedule = seed.Schedule,
                Barcode = $"DEMO-BC-{seed.ProductCode[^3..]}",
                ProductCode = seed.ProductCode,
                ReorderLevel = seed.ReorderLevel,
                UnitPrice = seed.BaseUnitPrice,
                RequiresPrescription = seed.RequiresPrescription,
                HsnCode = "30049099",
                GstRate = seed.GstRate,
                PackSize = 10,
                Status = "Active",
                Description = "Development demo record. Not for dispensing.",
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            medicine.Ingredients.Add(new MedicineIngredient
            {
                Medicine = medicine,
                Ingredient = ingredients[seed.Ingredient],
                Strength = seed.IngredientStrength,
                StrengthUnit = seed.IngredientUnit
            });
            medicine.Units.Add(new MedicineUnitMapping
            {
                Medicine = medicine,
                Unit = units[seed.BaseUnit],
                ConversionFactor = 1,
                Price = seed.BaseUnitPrice,
                IsBaseUnit = true,
                IsSellable = true
            });
            medicine.Units.Add(new MedicineUnitMapping
            {
                Medicine = medicine,
                Unit = units[seed.PackUnit],
                ConversionFactor = 10,
                Price = seed.PackPrice,
                IsBaseUnit = false,
                IsSellable = true
            });
            db.Medicines.Add(medicine);
            medicinesByCode.Add(seed.ProductCode, medicine);
        }
        await db.SaveChangesAsync(cancellationToken);

        var suppliers = new List<Supplier>();
        foreach (var name in SupplierNames)
        {
            var supplier = await db.Suppliers.SingleOrDefaultAsync(item => item.SupplierName == name, cancellationToken);
            if (supplier is null)
            {
                supplier = new Supplier
                {
                    SupplierName = name,
                    ContactPerson = "Demo Contact",
                    Email = "demo@example.invalid",
                    Address = "Development sample data only",
                    Status = "Active"
                };
                db.Suppliers.Add(supplier);
            }
            suppliers.Add(supplier);
        }

        var customers = new List<Customer>();
        for (var index = 1; index <= 15; index++)
        {
            var name = $"Demo Customer {index:00}";
            var customer = await db.Customers.SingleOrDefaultAsync(item => item.CustomerName == name, cancellationToken);
            if (customer is null)
            {
                customer = new Customer
                {
                    CustomerName = name,
                    Email = $"demo.customer{index:00}@example.invalid",
                    Address = "Development sample data only"
                };
                db.Customers.Add(customer);
            }
            customers.Add(customer);
        }
        await db.SaveChangesAsync(cancellationToken);

        var batchesByMedicine = Medicines.ToDictionary(
            seed => medicinesByCode[seed.ProductCode].Id,
            _ => new List<MedicineBatch>());
        var receiptMovements = new List<(MedicineBatch Batch, GoodsReceipt Receipt)>();
        for (var group = 0; group < Medicines.Length / 2; group++)
        {
            var orderDate = today.AddDays(-25 + group * 2);
            var supplier = suppliers[group % suppliers.Count];
            var order = new PurchaseOrder
            {
                OrderNumber = $"DEMO-PO-{group + 1:000}",
                Supplier = supplier,
                OrderDate = orderDate,
                ExpectedDeliveryDate = orderDate.AddDays(3),
                Status = "Received",
                CreatedBy = adminId
            };
            var receipt = new GoodsReceipt
            {
                ReceiptNumber = $"DEMO-GR-{group + 1:000}",
                PurchaseOrder = order,
                SupplierInvoiceNumber = $"DEMO-SUP-INV-{group + 1:000}",
                ReceivedDate = orderDate.AddDays(2),
                ReceivedBy = adminId,
                Status = "Received"
            };
            var orderTotal = 0m;
            var receivedTotal = 0m;

            foreach (var seed in Medicines.Skip(group * 2).Take(2))
            {
                var medicine = medicinesByCode[seed.ProductCode];
                var lineTotal = decimal.Round(seed.InitialQuantity * seed.UnitCost * (1 + seed.GstRate / 100m), 2);
                var orderItem = new PurchaseOrderItem
                {
                    PurchaseOrder = order,
                    MedicineId = medicine.Id,
                    OrderedQuantity = seed.InitialQuantity,
                    UnitPurchasePrice = seed.UnitCost,
                    ExpectedMrp = seed.PackMrp,
                    TaxRate = seed.GstRate,
                    TotalAmount = lineTotal
                };
                order.Items.Add(orderItem);
                orderTotal += lineTotal;
                receivedTotal += seed.InitialQuantity * seed.UnitCost;

                var batch = new MedicineBatch
                {
                    MedicineId = medicine.Id,
                    BatchNumber = $"DEMO-{seed.ProductCode}-01",
                    ManufacturingDate = today.AddMonths(-3),
                    ExpiryDate = today.AddMonths(18),
                    PurchasePrice = seed.UnitCost,
                    Mrp = seed.PackMrp,
                    SellingPrice = seed.BaseUnitPrice,
                    AvailableQuantity = seed.InitialQuantity,
                    Status = "Active"
                };
                db.MedicineBatches.Add(batch);
                batchesByMedicine[medicine.Id].Add(batch);
                var receiptLine = new GoodsReceiptItem
                {
                    GoodsReceipt = receipt,
                    PurchaseOrderItem = orderItem,
                    MedicineId = medicine.Id,
                    BatchNumber = batch.BatchNumber,
                    ManufacturingDate = batch.ManufacturingDate,
                    ExpiryDate = batch.ExpiryDate,
                    ReceivedQuantity = seed.InitialQuantity,
                    AcceptedQuantity = seed.InitialQuantity,
                    RejectedQuantity = 0,
                    PurchasePrice = seed.UnitCost,
                    Mrp = seed.PackMrp,
                    Batch = batch
                };
                db.GoodsReceiptItems.Add(receiptLine);
                receiptMovements.Add((batch, receipt));
            }

            order.TotalAmount = orderTotal;
            receipt.TotalReceivedValue = receivedTotal;
            db.PurchaseOrders.Add(order);
            db.GoodsReceipts.Add(receipt);
        }
        await db.SaveChangesAsync(cancellationToken);

        var nearExpiryBatches = new List<MedicineBatch>();
        var nearExpirySeeds = Medicines.Where(seed => seed.HasNearExpiryBatch).ToArray();
        for (var index = 0; index < nearExpirySeeds.Length; index++)
        {
            var seed = nearExpirySeeds[index];
            var medicine = medicinesByCode[seed.ProductCode];
            var batch = new MedicineBatch
            {
                MedicineId = medicine.Id,
                BatchNumber = $"DEMO-{seed.ProductCode}-EXP",
                ManufacturingDate = today.AddMonths(-12),
                ExpiryDate = today.AddDays(22 + index * 3),
                PurchasePrice = seed.UnitCost,
                Mrp = seed.PackMrp,
                SellingPrice = seed.BaseUnitPrice,
                AvailableQuantity = 12,
                Status = "Active"
            };
            db.MedicineBatches.Add(batch);
            batchesByMedicine[medicine.Id].Add(batch);
            nearExpiryBatches.Add(batch);
        }
        await db.SaveChangesAsync(cancellationToken);

        foreach (var (batch, receipt) in receiptMovements)
        {
            db.StockMovements.Add(new StockMovement
            {
                BatchId = batch.Id,
                MovementType = "Purchase",
                Quantity = batch.AvailableQuantity,
                PreviousQuantity = 0,
                NewQuantity = batch.AvailableQuantity,
                ReferenceType = "GoodsReceipt",
                ReferenceId = receipt.Id,
                PerformedBy = adminId,
                Reason = $"{receipt.ReceiptNumber} (development demo)"
            });
        }
        foreach (var batch in nearExpiryBatches)
        {
            db.StockMovements.Add(new StockMovement
            {
                BatchId = batch.Id,
                MovementType = "OpeningStock",
                Quantity = batch.AvailableQuantity,
                PreviousQuantity = 0,
                NewQuantity = batch.AvailableQuantity,
                ReferenceType = "DevelopmentSeed",
                PerformedBy = adminId,
                Reason = "Development demo near-expiry stock"
            });
        }
        await db.SaveChangesAsync(cancellationToken);

        var prescriptionsByProductCode = new Dictionary<string, Prescription>();
        var prescriptionSeeds = Medicines.Where(seed => seed.RequiresPrescription).ToArray();
        for (var index = 0; index < prescriptionSeeds.Length; index++)
        {
            var seed = prescriptionSeeds[index];
            var verified = index < 2;
            var prescription = new Prescription
            {
                PrescriptionNumber = $"DEMO-RX-{index + 1:000}",
                CustomerId = customers[index].Id,
                DoctorName = "Demo Prescriber",
                DoctorRegistrationNumber = $"DEMO-REG-{index + 1:000}",
                PrescriptionDate = today.AddDays(-index),
                VerifiedBy = verified ? adminId : null,
                VerificationStatus = verified ? "Verified" : "Pending",
                CreatedAt = DateTime.UtcNow.AddDays(-index)
            };
            prescription.Items.Add(new PrescriptionItem
            {
                Prescription = prescription,
                MedicineId = medicinesByCode[seed.ProductCode].Id,
                PrescribedQuantity = 50,
                DosageInstructions = "Sample data only",
                Duration = "Demo record"
            });
            db.Prescriptions.Add(prescription);
            prescriptionsByProductCode.Add(seed.ProductCode, prescription);
        }
        await db.SaveChangesAsync(cancellationToken);

        var overTheCounter = Medicines.Where(seed => !seed.RequiresPrescription).ToArray();
        var paymentMethods = new[] { "Cash", "UPI", "Card" };
        for (var saleIndex = 0; saleIndex < 15; saleIndex++)
        {
            var saleDate = DateTime.UtcNow.AddDays(-(saleIndex % 14));
            var customer = customers[saleIndex % customers.Count];
            var sale = new Sale
            {
                InvoiceNumber = $"DEMO-INV-{saleIndex + 1:0000}",
                CustomerId = customer.Id,
                CashierId = adminId,
                SaleDate = saleDate,
                CreatedAt = saleDate,
                PaymentStatus = "Paid",
                SaleStatus = "Completed",
                IdempotencyKey = $"development-demo-v1-{saleIndex + 1:0000}"
            };
            var lines = new List<(DemoMedicine Medicine, decimal Quantity, MedicineBatch Batch)>();
            if (saleIndex == 0)
            {
                var restrictedMedicine = prescriptionSeeds[0];
                var batch = FindAvailableBatch(batchesByMedicine[medicinesByCode[restrictedMedicine.ProductCode].Id], 1, today);
                lines.Add((restrictedMedicine, 1, batch));
            }
            else
            {
                var firstIndex = saleIndex * 3 % overTheCounter.Length;
                var secondIndex = (firstIndex + 3) % overTheCounter.Length;
                foreach (var (seed, quantity) in new[]
                {
                    (overTheCounter[firstIndex], (decimal)(1 + saleIndex % 3)),
                    (overTheCounter[secondIndex], (decimal)(1 + (saleIndex + 1) % 3))
                })
                {
                    var medicine = medicinesByCode[seed.ProductCode];
                    var batch = FindAvailableBatch(batchesByMedicine[medicine.Id], quantity, today);
                    lines.Add((seed, quantity, batch));
                }
            }

            var subtotal = 0m;
            var taxTotal = 0m;
            var movements = new List<StockMovement>();
            foreach (var (seed, quantity, batch) in lines)
            {
                var medicine = medicinesByCode[seed.ProductCode];
                var gross = decimal.Round(quantity * seed.BaseUnitPrice, 2);
                var tax = decimal.Round(gross * seed.GstRate / 100m, 2, MidpointRounding.AwayFromZero);
                var previous = batch.AvailableQuantity;
                batch.AvailableQuantity -= quantity;
                batch.Version++;
                subtotal += gross;
                taxTotal += tax;
                sale.Items.Add(new SaleItem
                {
                    Sale = sale,
                    MedicineId = medicine.Id,
                    BatchId = batch.Id,
                    UnitSold = seed.BaseUnitAbbreviation,
                    Quantity = quantity,
                    BaseQuantity = quantity,
                    UnitPrice = seed.BaseUnitPrice,
                    TaxRate = seed.GstRate,
                    HsnCode = medicine.HsnCode,
                    CgstAmount = decimal.Round(tax / 2m, 2, MidpointRounding.AwayFromZero),
                    SgstAmount = tax - decimal.Round(tax / 2m, 2, MidpointRounding.AwayFromZero),
                    TotalAmount = gross + tax
                });
                movements.Add(new StockMovement
                {
                    BatchId = batch.Id,
                    MovementType = "Sale",
                    Quantity = -quantity,
                    PreviousQuantity = previous,
                    NewQuantity = batch.AvailableQuantity,
                    ReferenceType = "Sale",
                    PerformedBy = adminId,
                    Reason = sale.InvoiceNumber
                });
            }

            sale.Subtotal = subtotal;
            sale.TaxAmount = taxTotal;
            sale.GrandTotal = subtotal + taxTotal;
            db.Sales.Add(sale);
            await db.SaveChangesAsync(cancellationToken);

            foreach (var movement in movements)
            {
                movement.ReferenceId = sale.Id;
                db.StockMovements.Add(movement);
            }
            db.Payments.Add(new Payment
            {
                SaleId = sale.Id,
                PaymentMethod = paymentMethods[saleIndex % paymentMethods.Length],
                Amount = sale.GrandTotal,
                TransactionReference = $"DEMO-PAY-{saleIndex + 1:0000}",
                PaymentDate = saleDate,
                PaymentStatus = "Completed"
            });
            if (saleIndex == 0)
            {
                var item = sale.Items.Single();
                var seed = prescriptionSeeds[0];
                var prescription = prescriptionsByProductCode[seed.ProductCode];
                var medicine = medicinesByCode[seed.ProductCode];
                db.RestrictedDrugRegister.Add(new RestrictedDrugRegister
                {
                    SaleId = sale.Id,
                    SaleItemId = item.Id,
                    PrescriptionId = prescription.Id,
                    MedicineId = medicine.Id,
                    BatchId = item.BatchId,
                    PatientName = customer.CustomerName,
                    PrescriberName = prescription.DoctorName,
                    PrescriberRegistrationNo = prescription.DoctorRegistrationNumber,
                    QuantityDispensed = item.BaseQuantity,
                    DispensedBy = adminId,
                    DispensedAt = saleDate
                });
            }
            await db.SaveChangesAsync(cancellationToken);
        }

        foreach (var batch in nearExpiryBatches)
        {
            var medicine = medicinesByCode.Values.Single(item => item.Id == batch.MedicineId);
            db.Notifications.Add(new Notification
            {
                Title = "Demo: batch approaching expiry",
                Message = $"{medicine.Name}, batch {batch.BatchNumber}, is sample stock expiring soon.",
                NotificationType = "Expiry",
                RecipientId = adminId,
                ReferenceType = "MedicineBatch",
                ReferenceId = batch.Id,
                CreatedAt = DateTime.UtcNow
            });
            db.ExpiryActions.Add(new ExpiryAction
            {
                BatchId = batch.Id,
                ActionType = "Review",
                ValueAtRisk = batch.AvailableQuantity * batch.PurchasePrice,
                Status = "Open",
                Remarks = "Development demo record"
            });
        }

        foreach (var seed in Medicines.Where(seed => seed.InitialQuantity <= seed.ReorderLevel))
        {
            var medicine = medicinesByCode[seed.ProductCode];
            var currentStock = batchesByMedicine[medicine.Id].Sum(batch => batch.AvailableQuantity);
            db.ReorderSuggestions.Add(new ReorderSuggestion
            {
                MedicineId = medicine.Id,
                SuggestedQuantity = Math.Max(seed.ReorderLevel * 2 - currentStock, seed.ReorderLevel),
                CurrentStock = currentStock,
                AverageDailySales = 2,
                LeadTimeDays = 7,
                SuggestedSupplierId = suppliers[0].Id,
                Status = "New",
                GeneratedAt = DateTime.UtcNow
            });
            db.Notifications.Add(new Notification
            {
                Title = "Demo: low stock",
                Message = $"{medicine.Name} has a sample stock level at or below its reorder point.",
                NotificationType = "LowStock",
                RecipientId = adminId,
                ReferenceType = "Medicine",
                ReferenceId = medicine.Id,
                CreatedAt = DateTime.UtcNow
            });
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    private static MedicineBatch FindAvailableBatch(
        IEnumerable<MedicineBatch> batches,
        decimal quantity,
        DateOnly today) =>
        batches.Where(batch => batch.Status == "Active" && batch.ExpiryDate >= today && batch.AvailableQuantity >= quantity)
            .OrderBy(batch => batch.ExpiryDate)
            .ThenBy(batch => batch.Id)
            .FirstOrDefault()
        ?? throw new InvalidOperationException("The development seed stock is insufficient for its sample sales.");

    private sealed record DemoMedicine(
        string ProductCode,
        string Name,
        string GenericName,
        string Strength,
        string DosageForm,
        string Schedule,
        bool RequiresPrescription,
        string Category,
        string Manufacturer,
        string Ingredient,
        decimal IngredientStrength,
        string IngredientUnit,
        decimal GstRate,
        string BaseUnit,
        string PackUnit,
        decimal BaseUnitPrice,
        decimal PackPrice,
        decimal UnitCost,
        decimal PackMrp,
        decimal ReorderLevel,
        decimal InitialQuantity,
        bool HasNearExpiryBatch)
    {
        public string BaseUnitAbbreviation => BaseUnit switch
        {
            "Tablet" => "tab",
            "Capsule" => "cap",
            "Pack" => "pack",
            _ => BaseUnit
        };
    }
}
