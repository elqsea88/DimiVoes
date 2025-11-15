using DimiVoestalpine.Components.Layout;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Data.SqlClient;
using Microsoft.Maui.Controls;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DimiVoestalpine.Components.Pages
{
    public partial class Login
    {
        public string ConnectionString { get; set; } = string.Empty;
        private bool showPassword = false; // Variable para controlar la visibilidad de la contraseña




        private EditContext? editContext;
        private User user = new User();
        private string errorMessage { get; set; } = string.Empty;
        private bool isLoading { get; set; } = false;
        protected override void OnInitialized()
        {
            editContext = new EditContext(user);
            base.OnInitialized();
        }

        // Método para alternar la visibilidad de la contraseña
        private void TogglePasswordVisibility()
        {
            showPassword = !showPassword;
            StateHasChanged(); // Forzar actualización de la UI
        }
 


        //produccion
        public async Task HandleOnValidSubmit()
        {
            isLoading = true;

            //var claveencriptada = await GenerarClaveEncryp(user.Password);
            //await MostrarMensaje(claveencriptada);
            //quitar para iniciar sesion corerectamente
            //return;

            try
            {
                if (await AuthenticationService.VerifyLogin(user.Username, user.Password))
                {
                    var result = await AuthenticationService.Login(user.Username);
                    Application.Current.MainPage = new MainPage();
                }
                else
                {
                    await MostrarMensaje("Usuario o contraseña incorrectos.");
                    // NO reiniciamos el estado de showPassword para mantener la visibilidad
                    return;
                }
            }
            catch (Exception ex)
            {
                await MostrarMensaje("Hubo un error al intentar iniciar sesión. Inténtalo nuevamente.");
            }
            finally
            {
                isLoading = false;
            }
        }






        private async Task<string> GenerarClaveEncryp(string enplano)
        {
            try
            {
                int saltos = 12;

                string claveencriptada = await Task.Run(() => BCrypt.Net.BCrypt.HashPassword(enplano, saltos));
                return claveencriptada;
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                throw;
            }
        }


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
