using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using RepairShop.IntegrationTests.TestDoubles;

namespace RepairShop.IntegrationTests.Scenarios;

[Collection(nameof(IntegrationTestCollection))]
public sealed class InventoryConcurrencyScenarioTests(CustomWebApplicationFactory factory)
{
    [Fact]
    public async Task UsePart_FiveConcurrentRequestsForLastTwoUnits_ShouldAllowExactlyTwoAndNeverGoNegative()
    {
        var admin = await TestUserSeeder.SeedUserAsync(factory.Services, "Admin", "conc-admin");
        var receptionist = await TestUserSeeder.SeedUserAsync(factory.Services, "Receptionist", "conc-recep");
        var technician = await TestUserSeeder.SeedUserAsync(factory.Services, "Technician", "conc-tech");
        var customer = await TestUserSeeder.SeedUserAsync(factory.Services, "Customer", "conc-cust");

        var setupClient = factory.CreateClient();
        setupClient.AuthorizeAs(admin.Token);

        var sku = $"CONC-{Guid.NewGuid():N}"[..16];
        var createPartRes = await setupClient.PostAsJsonAsync("/api/parts", new
        {
            name = $"Pin Test Concurrency {sku}",
            sku,
            costPrice = 100000m,
            unitPrice = 200000m,
            category = "Battery",
            compatibleDeviceType = "Phone",
            unit = "cái",
            minStockThreshold = 1
        });
        var partId = (await createPartRes.ReadAsAsync<JsonElement>()).GetProperty("id").GetGuid();

        (await setupClient.PostAsJsonAsync("/api/inventory/transactions", new
        {
            partId,
            type = "Import",
            quantity = 2
        })).StatusCode.Should().Be(HttpStatusCode.OK);

        setupClient.AuthorizeAs(receptionist.Token);
        var (ticketId, quoteId) = await WorkflowHelpers.CreateTicketUpToQuote(
            setupClient, technician.Token, technician.UserId, customer.UserId, customer.CustomerId);

        setupClient.AuthorizeAs(customer.Token);
        (await setupClient.PatchAsync($"/api/quotes/{quoteId}/approve", null)).StatusCode.Should().Be(HttpStatusCode.OK);

        // Fire 5 independent concurrent HTTP requests requesting qty = 1 against stock = 2
        var tasks = Enumerable.Range(0, 5)
            .Select(_ =>
            {
                var client = factory.CreateClient();
                client.AuthorizeAs(technician.Token);
                return client.PostAsJsonAsync($"/api/tickets/{ticketId}/parts", new
                {
                    partId,
                    quantity = 1
                });
            })
            .ToList();

        var responses = await Task.WhenAll(tasks);

        responses.Count(r => r.StatusCode == HttpStatusCode.OK)
            .Should().Be(2, "chỉ được phép xuất đúng 2 linh kiện hiện có nhờ pg_advisory_xact_lock");
        responses.Count(r => r.StatusCode == HttpStatusCode.Conflict)
            .Should().Be(3, "3 yêu cầu vượt tồn kho phải nhận 409 Conflict");

        var verifyClient = factory.CreateClient();
        verifyClient.AuthorizeAs(technician.Token);
        var inventoryRes = await verifyClient.GetAsync("/api/inventory");
        var inventory = (await inventoryRes.ReadAsAsync<JsonElement>()).EnumerateArray()
            .First(i => i.GetProperty("partId").GetGuid() == partId);
        inventory.GetProperty("quantityOnHand").GetInt32()
            .Should().Be(0, "tồn kho cuối cùng phải bằng 0 và không bao giờ âm");
    }
}
