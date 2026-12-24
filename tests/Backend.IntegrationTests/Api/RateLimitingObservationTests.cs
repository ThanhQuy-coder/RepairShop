using System.Net;
using FluentAssertions;
using Xunit.Abstractions;

namespace RepairShop.IntegrationTests.Api;

/// <summary>
/// ISS-012 Observation Test (DEC-ISS-HOLD): chỉ quan sát và ghi nhận hành vi thực tế của
/// middleware Rate Limiter (đang đặt sau MapControllers() trong Program.cs).
/// TUYỆT ĐỐI KHÔNG tự ý sửa Program.cs hoặc AppointmentsController trước khi có quyết định sản phẩm.
/// </summary>
[Collection(nameof(IntegrationTestCollection))]
public sealed class RateLimitingObservationTests(
    CustomWebApplicationFactory factory,
    ITestOutputHelper output)
{
    [Fact]
    public async Task PublicTrackingEndpoint_ObserveActualRateLimitBehavior_Iss012()
    {
        using var client = factory.CreateClient();
        var statuses = new List<HttpStatusCode>();

        // PublicTrackingPolicy có PermitLimit = 20 / phút; gửi 25 request liên tiếp để quan sát.
        for (var i = 0; i < 25; i++)
        {
            var response = await client.GetAsync("/api/public/tickets/RT-20990101-9999/tracking");
            statuses.Add(response.StatusCode);
        }

        var count429 = statuses.Count(s => s == HttpStatusCode.TooManyRequests);
        var count404 = statuses.Count(s => s == HttpStatusCode.NotFound);

        output.WriteLine(
            $"[ISS-012 OBSERVATION] Sent 25 requests to PublicTrackingPolicy (PermitLimit=20/min): 404={count404}, 429={count429}, Distinct=[{string.Join(", ", statuses.Distinct())}]");

        // Test quan sát: chỉ khẳng định server phản hồi hợp lệ (404 hoặc 429), không áp đặt 429 cứng
        // vì vị trí app.UseRateLimiter() đang đóng băng theo DEC-ISS-HOLD.
        statuses.Should().OnlyContain(s =>
            s == HttpStatusCode.NotFound || s == HttpStatusCode.TooManyRequests);
    }
}
