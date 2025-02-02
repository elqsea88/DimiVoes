using Dapper;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BCrypt.Net;
using System.Diagnostics;
namespace DimiVoestalpine.Domain.Entities
{
    public class AuthenticationService
    {
        public bool IsAuthenticated { get; private set; }
        public bool CargaOrdenes { get; private set; }
        public bool VerTickets { get; private set; }
        public bool Catalogo { get; private set; }
        public bool Bitacora { get; private set; }
        public string ConnectionString { get; set; } = string.Empty;
        public event Action OnAuthenticationChanged;

        public AuthenticationService(string connectionString)
        {
            ConnectionString = connectionString;
            CargaOrdenes = false;
            VerTickets = false;
            Catalogo = false;
        }
        ////produccion
        public async Task<bool> VerifyLogin(string username, string password)

        {
            using (var conn = new SqlConnection(ConnectionString))
            {
                await conn.OpenAsync();

                var query = "SELECT Contrasena FROM Usuarios WHERE Nombre_Usuario = @Username ";
                var command = new SqlCommand(query, conn);
                command.Parameters.AddWithValue("@Username", username);

                var storedHash = (await command.ExecuteScalarAsync()) as string;

                Debug.WriteLine($"Hash almacenado: {storedHash}");

                if (storedHash != null)
                {
                    bool isValid = BCrypt.Net.BCrypt.Verify(password, storedHash);
                    Debug.WriteLine($"¿Contraseña válida?: {isValid}");

                    return isValid;
                }
                else
                {
                    Debug.WriteLine("Usuario no encontrado o error en la consulta.");
                    return false;
                }
            }
        }



        public async Task<List<string>> Login(string username)
        {
            List<string> result = new List<string>();
            using (var conn = new SqlConnection(ConnectionString))
            {
                conn.Open();
                try
                {
                    string sql = "SELECT p.nombre_permiso " +
                                 "FROM permisos p " +
                                 "JOIN perfil_permisos pp ON p.permiso_id = pp.permiso_id " +
                                 "JOIN usuario_perfiles up ON pp.perfil_id = up.perfil_id " +
                                 "WHERE up.usuario_id in (SELECT u.Usuario_Id " +
                                 "FROM usuarios u " +
                                 "JOIN usuario_perfiles up ON u.usuario_id = up.usuario_id " +
                                 "JOIN perfiles p ON up.perfil_id = p.perfil_id " +
                                 "WHERE u.Nombre_Usuario = @User )";
                    // Usa QueryAsync para obtener una lista de resultados
                    result = (await conn.QueryAsync<string>(sql, new { User = username })).ToList();

                    if (result.Any())
                    {
                        foreach (var item in result)
                        {
                            if (item.Equals("CargaOrdenes"))
                                CargaOrdenes = true;
                            if (item.Equals("Vertickets"))
                                VerTickets = true;
                            if (item.Equals("Catalogo"))
                                Catalogo = true;
                            if (item.Equals("Catalogo"))
                                Bitacora = true;
                        }
                    }

                    NotifyAuthenticationChanged();
                    return result;
                }
                catch (Exception ex)
                {
                    throw;  // Lanza la excepción si algo sale mal
                }
            }
        }



        /// <summary>
        /// local
        /// </summary>
        //public async Task<List<string>> Login(string username)
        //{
        //    // Lista de permisos simulados para pruebas
        //    List<string> permisosPrueba = new List<string> { "CargaOrdenes", "Vertickets", "Catalogo" };

        //    // Activar variables de menú basadas en los permisos simulados
        //    foreach (var permiso in permisosPrueba)
        //    {
        //        if (permiso.Equals("CargaOrdenes"))
        //            CargaOrdenes = true;
        //        if (permiso.Equals("Vertickets"))
        //            VerTickets = true;
        //        if (permiso.Equals("Catalogo"))
        //            Catalogo = true;
        //    }

        //    // Notificar cambios en la autenticación si es necesario
        //    NotifyAuthenticationChanged();

        //    // Simular un tiempo de espera para imitar el comportamiento de una consulta real
        //    await Task.Delay(500);

        //    // Retornar la lista de permisos simulados
        //    return permisosPrueba;
        //}



        public void Logout()
        {
            IsAuthenticated = false;
            NotifyAuthenticationChanged();
        }
        // Método para encriptar (hashear) la contraseña
        private string HashPassword(string password)
        {
            return BCrypt.Net.BCrypt.HashPassword(password); // Genera un hash con bcrypt
        }

        // Método para verificar la contraseña ingresada con el hash almacenado
        private bool VerifyPassword(string enteredPassword, string storedHash)
        {
            return BCrypt.Net.BCrypt.Verify(enteredPassword, storedHash); // Verifica la contraseña con el hash
        }
        private void NotifyAuthenticationChanged() => OnAuthenticationChanged?.Invoke();
    }
}
