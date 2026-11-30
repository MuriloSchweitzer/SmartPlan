using System.Security.Cryptography;

namespace SmartPlan.Services;

public sealed class PasswordHasher
{
    private const int Iteracoes = 120_000;
    private const int TamanhoSalt = 16;
    private const int TamanhoHash = 32;

    public string Hash(string senha)
    {
        ValidarSenha(senha);
        var salt = RandomNumberGenerator.GetBytes(TamanhoSalt);
        var hash = Rfc2898DeriveBytes.Pbkdf2(senha, salt, Iteracoes, HashAlgorithmName.SHA256, TamanhoHash);
        return $"PBKDF2-SHA256${Iteracoes}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
    }

    public bool Verificar(string senha, string valorArmazenado)
    {
        try
        {
            var partes = valorArmazenado.Split('$');
            if (partes.Length != 4 || partes[0] != "PBKDF2-SHA256") return false;
            var iteracoes = int.Parse(partes[1]);
            var salt = Convert.FromBase64String(partes[2]);
            var esperado = Convert.FromBase64String(partes[3]);
            var atual = Rfc2898DeriveBytes.Pbkdf2(senha, salt, iteracoes, HashAlgorithmName.SHA256, esperado.Length);
            return CryptographicOperations.FixedTimeEquals(atual, esperado);
        }
        catch
        {
            return false;
        }
    }

    public static void ValidarSenha(string senha)
    {
        if (string.IsNullOrWhiteSpace(senha) || senha.Length < 6)
            throw new ArgumentException("A senha deve ter pelo menos 6 caracteres.");
    }
}
