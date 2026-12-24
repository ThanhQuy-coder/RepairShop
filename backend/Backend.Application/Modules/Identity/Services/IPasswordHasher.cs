namespace RepairShop.Application.Modules.Identity.Services;

internal interface IPasswordHasher
{
    string Hash(string plainPassword);
    bool Verify(string plainPassword, string hashedPassword);
}
