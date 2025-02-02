using DimiVoestalpine.Components.Layout;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Maui.Controls;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DimiVoestalpine.Components.Pages
{
    public partial class Login
    {
        private EditContext? editContext;
        private User user = new User();
        private string errorMessage { get; set; } = string.Empty;
        private bool isLoading { get; set; } = false;
        protected override void OnInitialized()
        {
            editContext = new EditContext(user);
            base.OnInitialized();
        }

        public async Task HandleOnValidSubmit()
        {
            isLoading = true;
            try
            {
                if (await AuthenticationService.VerifyLogin(user.Username, user.Password))
                {
                    var result = await AuthenticationService.Login(user.Username);

                    if (!result.Any())
                    {
                        await MostrarMensaje("El usuario no tiene permisos asignados, contacte al administrador.");
                        return;
                    }
                    Console.WriteLine($"Usuario: {user.Username}, Contraseña: {user.Password}");
                    Application.Current.MainPage = new MainPage();
                }
                else
                {
                    await MostrarMensaje("Usuario o contraseña incorrectos.");
                    return;
                }

            }
            catch (Exception ex)
            {
                await MostrarMensaje("Hubo un error al intentar iniciar sesión. Inténtalo nuevamente.");
            }
            finally
            {
                // Cuando el proceso termine (exitoso o fallido), dejamos de mostrar el "Cargando..."
                isLoading = false;
            }
        }





        //local
        //public async Task HandleOnValidSubmit()
        //{
        //    isLoading = true;
        //    try
        //    {
        //        string defaultUsername = "admin";
        //        string defaultPassword = "123456";

        //        if (user.Username == defaultUsername && user.Password == defaultPassword)
        //        {
        //            // Saltar validación de permisos para pruebas
        //            Console.WriteLine($"Pruebas habilitadas: Usuario {user.Username} entró sin validación de permisos.");

        //            // Simular login exitoso
        //            Application.Current.MainPage = new MainPage();
        //            return; // Salir de la función
        //        }
        //        else
        //        {
        //            await MostrarMensaje("Usuario o contraseña incorrectos.");
        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        await MostrarMensaje("Hubo un error al intentar iniciar sesión. Inténtalo nuevamente.");
        //    }
        //    finally
        //    {
        //        isLoading = false;
        //    }
        //}
        private async Task MostrarMensaje(string mensaje)
        {
            errorMessage = mensaje;
            await InvokeAsync(StateHasChanged);

            var timer = new System.Timers.Timer(12000);
            timer.Elapsed += async (sender, e) =>
            {
                errorMessage = string.Empty;
                await InvokeAsync(StateHasChanged);
                timer.Dispose();
            };
            timer.Start();
        }
    }
    public class User
    {
        [Required(ErrorMessage = "El nombre de usuario es obligatorio.")]
        public string Username { get; set; } = string.Empty;

        [Required(ErrorMessage = "La contraseña es obligatoria.")]
        [MinLength(6, ErrorMessage = "La contraseña debe tener al menos 6 caracteres.")]
        public string Password { get; set; } = string.Empty;
    }
}
