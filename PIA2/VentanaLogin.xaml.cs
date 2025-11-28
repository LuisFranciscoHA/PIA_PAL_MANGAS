using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Navigation;
using Newtonsoft.Json;
using PIA2;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Threading.Tasks;
using System.Xml;
using Windows.Foundation;
using Windows.Foundation.Collections;

// To learn more about WinUI, the WinUI project structure,Luis Francisco Hernandez Arriaga
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace PIA2
{
    /// <summary>
    /// An empty window that can be used on its own or navigated to within a Frame.
    /// </summary>
    /// 
    public sealed partial class VentanaLogin : Window
    {
        private string rutaArchivo = @"C:\Users\Paco Arriaga\Downloads\usuarios.json";
        private string username;

        public VentanaLogin()
        {
            this.InitializeComponent();
        }

        public VentanaLogin(string user, string password)
        {
            this.InitializeComponent();
            this.username= user;
        }

        private async void LogButton_Click(object sender, RoutedEventArgs e)
        {
            string usuario = UserTextBox.Text.Trim();
            string password = PasswordBox.Password;

            if (!File.Exists(rutaArchivo))
            {
                await new ContentDialog
                {
                    Title = "Error",
                    Content = "No existe el archivo de usuarios. Crea un nuevo usuario o verifica la ruta.",
                    CloseButtonText = "Reintentar",
                    XamlRoot = this.Content.XamlRoot
                }.ShowAsync();
                return;
            }

            string json = File.ReadAllText(rutaArchivo);
            var usuarios = JsonConvert.DeserializeObject<List<Usuario>>(json);

            bool valido = usuarios.Exists(u => u.Nombre == usuario && u.Password == password);

            var dialogo = new ContentDialog
            {
                XamlRoot = this.Content.XamlRoot,
                Title = valido ? "Inicio de sesión exitoso" : "Inicio fallido",
                Content = valido ? $"¡Bienvenido {usuario}! Accediendo al Control de Inventario." : "Usuario o contraseña incorrectos.",
                CloseButtonText = "OK"
            };

            var resultado = await dialogo.ShowAsync();

            if (valido && resultado == ContentDialogResult.None)
            {
                var Ventana = new VentanaInv();
                Ventana.Activate();
                this.Close();
            }
        }



        private void CrearUsuario_Click(object sender, RoutedEventArgs e)
        {
            var ventana_registro = new VentanaRegistro();
            ventana_registro.Activate();
            this.Close();

        }

        private void Volver_Click(object sender, RoutedEventArgs e)
        {
            var ventanaPrincipal = new MainWindow();
            ventanaPrincipal.Activate();
            this.Close();
        }
    }
}
   