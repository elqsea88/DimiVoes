using Dapper;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BCrypt.Net;
using System.Diagnostics;
using Microsoft.AspNetCore.Components;
namespace DimiVoestalpine.Domain.Entities
{
    public class AuthenticationService
    {
        public bool IsAuthenticated { get; private set; }
        public bool CargaOrdenes { get; private set; }
        public bool VerTickets { get; private set; }
        public bool Catalogo { get; private set; }
        public bool Bitacora { get; private set; }
        public bool Lineaempaques { get; private set; }
        public bool Registrolineaempaques { get; private set; }
        public bool Consumos { get; private set; }
        public bool CargaMasiva { get; private set; }

        public bool HistorialEmpaques { get; private set; }
        


        public string ConnectionString { get; set; } = string.Empty;
        public event Action OnAuthenticationChanged;

        public AuthenticationService(string connectionString)
        {
            ConnectionString = connectionString;
            CargaOrdenes = false;
            VerTickets = false;
            Catalogo = false;
            Bitacora = false;
            Lineaempaques = false;
            Registrolineaempaques = false;
            Consumos = false;
        }
        public async Task<bool> VerifyLogin(string username, string password)

        {

            using (var conn = new SqlConnection(ConnectionString))
            {
                await conn.OpenAsync();


                var query = "SELECT Contrasena FROM Usuarios WHERE Nombre_Usuario = @Username ";
                var command = new SqlCommand(query, conn);
                command.Parameters.AddWithValue("@Username", username);

                var storedHash = (await command.ExecuteScalarAsync()) as string;


                try
                {
                    bool esValida = BCrypt.Net.BCrypt.Verify(password, storedHash);

                    if (esValida)
                    {
                        return true;
                    }
                    else
                    {
                        return false;

                    }
                }
                catch (Exception ex)
                {
                    return false;
                }

            }
        }



        //public async Task<List<string>> Login(string username)
        //{
        //    List<string> result = new List<string>();
        //    using (var conn = new SqlConnection(ConnectionString))
        //    {
        //        conn.Open();
        //        try
        //        {
        //            string sql = "SELECT p.nombre_permiso " +
        //                         "FROM permisos p " +
        //                         "JOIN perfil_permisos pp ON p.permiso_id = pp.permiso_id " +
        //                         "JOIN usuario_perfiles up ON pp.perfil_id = up.perfil_id " +
        //                         "WHERE up.usuario_id in (SELECT u.Usuario_Id " +
        //                         "FROM usuarios u " +
        //                         "JOIN usuario_perfiles up ON u.usuario_id = up.usuario_id " +
        //                         "JOIN perfiles p ON up.perfil_id = p.perfil_id " +
        //                         "WHERE u.Nombre_Usuario = @User )";
        //            result = (await conn.QueryAsync<string>(sql, new { User = username })).ToList();

        //            if (result.Any())
        //            {
        //                IsAuthenticated = true;
        //                Debug.WriteLine("Usuario autenticado. IsAuthenticated = true");
        //                foreach (var item in result)
        //                {
        //                    if (item.Equals("CargaOrdenes"))
        //                        CargaOrdenes = true;
        //                    if (item.Equals("Vertickets"))
        //                        VerTickets = true;
        //                    if (item.Equals("Catalogo"))
        //                        Catalogo = true;
        //                    if (item.Equals("Bitacora"))
        //                        Bitacora = true;
        //                    if (item.Equals("Lineaempaques"))
        //                        Lineaempaques = true;
        //                    if (item.Equals("Registrolineaempaques"))
        //                        Registrolineaempaques = true;
        //                    if (item.Equals("Consumos"))
        //                        Consumos = true;
        //                }
        //            }

        //            NotifyAuthenticationChanged();
        //            return result;
        //        }
        //        catch (Exception ex)
        //        {
        //            Debug.WriteLine("Error en Login: " + ex.Message);
        //            throw;
        //        }
        //    }
        //}
        public async Task<List<string>> Login(string username)
        {
            List<string> result = new List<string>();
            using (var conn = new SqlConnection(ConnectionString))
            {
                await conn.OpenAsync();
                try
                {
                    string hash = BCrypt.Net.BCrypt.HashPassword("Admin123");
                    Console.WriteLine(hash);
                    // CONSULTA CORREGIDA - SIN SUBQUERY
                    string sql = @"SELECT p.nombre_permiso 
                           FROM permisos p 
                           JOIN perfil_permisos pp ON p.permiso_id = pp.permiso_id 
                           JOIN usuario_perfiles up ON pp.perfil_id = up.perfil_id 
                           JOIN usuarios u ON up.usuario_id = u.usuario_id 
                           WHERE u.Nombre_Usuario = @User";

                    Console.WriteLine($"Ejecutando consulta para usuario: {username}");
                    Console.WriteLine($"SQL: {sql}");

                    result = (await conn.QueryAsync<string>(sql, new { User = username })).ToList();

                    // LOGGING DETALLADO
                    Console.WriteLine($"Permisos encontrados para {username}:");
                    foreach (var permiso in result)
                    {
                        Console.WriteLine($"- {permiso}");
                    }
                    Console.WriteLine($"Total de permisos: {result.Count}");

                    if (result.Any())
                    {
                        IsAuthenticated = true;
                        Console.WriteLine("Usuario autenticado correctamente");

                        // Reiniciar todos los permisos
                        ResetAllPermissions();

                        // Asignar permisos
                        foreach (var item in result)
                        {
                            Console.WriteLine($"Procesando permiso: {item}");

                            if (item.Equals("CargaOrdenes", StringComparison.OrdinalIgnoreCase))
                                CargaOrdenes = true;
                            else if (item.Equals("Vertickets", StringComparison.OrdinalIgnoreCase))
                                VerTickets = true;
                            else if (item.Equals("Catalogo", StringComparison.OrdinalIgnoreCase))
                                Catalogo = true;
                            else if (item.Equals("Bitacora", StringComparison.OrdinalIgnoreCase))
                                Bitacora = true;
                            else if (item.Equals("Lineaempaques", StringComparison.OrdinalIgnoreCase))
                                Lineaempaques = true;
                            else if (item.Equals("Registrolineaempaques", StringComparison.OrdinalIgnoreCase))
                                Registrolineaempaques = true;
                            else if (item.Equals("Consumos", StringComparison.OrdinalIgnoreCase))
                                Consumos = true;
                            else if (item.Equals("CargaMasiva", StringComparison.OrdinalIgnoreCase))
                                CargaMasiva = true;
                        }

                        // LOG FINAL
                        Console.WriteLine("ESTADO FINAL DE PERMISOS:");
                        Console.WriteLine($"- Lineaempaques: {Lineaempaques}");
                        Console.WriteLine($"- Registrolineaempaques: {Registrolineaempaques}");
                        Console.WriteLine($"- CargaOrdenes: {CargaOrdenes}");
                        Console.WriteLine($"- VerTickets: {VerTickets}");
                    }
                    else
                    {
                        Console.WriteLine("NO se encontraron permisos para el usuario");
                    }

                    NotifyAuthenticationChanged();
                    return result;
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"ERROR en Login: {ex.Message}");
                    Console.WriteLine($"Stack Trace: {ex.StackTrace}");
                    throw;
                }
            }
        }

        // Método auxiliar para reiniciar permisos
        private void ResetAllPermissions()
        {
            CargaOrdenes = false;
            VerTickets = false;
            Catalogo = false;
            Bitacora = false;
            Lineaempaques = false;
            Registrolineaempaques = false;
            Consumos = false;
        }




        public void Logout(NavigationManager navigationManager)
        {
            IsAuthenticated = false;
            CargaOrdenes = false;
            VerTickets = false;
            Catalogo = false;
            Bitacora = false;
            Lineaempaques = false;
            Registrolineaempaques = false;
            Consumos = false;
            NotifyAuthenticationChanged();
            navigationManager.NavigateTo("/login", forceLoad: true); // Redirige directamente a /login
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

