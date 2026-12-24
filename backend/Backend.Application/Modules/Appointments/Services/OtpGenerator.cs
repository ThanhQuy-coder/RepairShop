using System.Security.Cryptography;

namespace RepairShop.Application.Modules.Appointments.Services;

internal sealed class OtpGenerator : IOtpGenerator
{
    public string GenerateNumericOtp()
    {
        int number = RandomNumberGenerator.GetInt32(0, 1_000_000);
        return number.ToString("D6");
    }
}
