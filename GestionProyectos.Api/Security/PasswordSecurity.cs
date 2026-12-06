using System;
using System.Security.Cryptography;

namespace GestionProyectos.Api.Security
{
    public static class PasswordSecurity
    {
        private const int Iteraciones = 120000;

        public static string CrearHash(string password)
        {
            byte[] salt = new byte[16];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(salt);
            using (var pbkdf2 = new Rfc2898DeriveBytes(password, salt, Iteraciones, HashAlgorithmName.SHA256))
            {
                return "PBKDF2$" + Iteraciones + "$" + Convert.ToBase64String(salt) +
                       "$" + Convert.ToBase64String(pbkdf2.GetBytes(32));
            }
        }

        public static bool Verificar(string password, string almacenado)
        {
            try
            {
                string[] partes = almacenado.Split('$');
                if (partes.Length != 4 || partes[0] != "PBKDF2") return false;
                int iteraciones = int.Parse(partes[1]);
                if (iteraciones < 10000 || iteraciones > 2000000) return false;
                byte[] salt = Convert.FromBase64String(partes[2]);
                byte[] esperado = Convert.FromBase64String(partes[3]);
                using (var pbkdf2 = new Rfc2898DeriveBytes(password, salt, iteraciones, HashAlgorithmName.SHA256))
                {
                    byte[] recibido = pbkdf2.GetBytes(esperado.Length);
                    int diferencia = recibido.Length ^ esperado.Length;
                    for (int i = 0; i < recibido.Length; i++) diferencia |= recibido[i] ^ esperado[i];
                    return diferencia == 0;
                }
            }
            catch { return false; }
        }
    }
}
