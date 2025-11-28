using PIA2;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace PIA2
{
    /// <summary>
    /// An empty window that can be used on its own or navigated to within a Frame.
    /// </summary>
    public sealed partial class VentanaRegistro : Window
    {
        private string rutaArchivo = @"C:\Users\Paco Arriaga\Downloads\usuarios.json";
        private List<Usuario> usuarios = new();

        public VentanaRegistro()
        {
            this.InitializeComponent();
            abrir_json();
        }

        private void abrir_json()
        {
            if (File.Exists(rutaArchivo))
            {
                string archivo = File.ReadAllText(rutaArchivo);
                usuarios = JsonConvert.DeserializeObject<List<Usuario>>(archivo) ?? new List<Usuario>();
            }
        }

   
        private void LimpiarCampos()
        {
            UserTextBox.Text = string.Empty;
            PasswordBox.Password = string.Empty;
        }


        private async void Guardar_Click(object sender, RoutedEventArgs e)
        {
            string nombre = UserTextBox.Text.Trim();
            string password = PasswordBox.Password.Trim();

            if (string.IsNullOrWhiteSpace(nombre) || string.IsNullOrWhiteSpace(password))
            {
                await MostrarDialogo("Error", "No puede haber campos vacíos.");
                return;
            }

            if (nombre.Length > 35)
            {
                await MostrarDialogo("Error de Longitud", $"El nombre de usuario no puede exceder los 35 caracteres. (Actual: {nombre.Length})");
                return;
            }

            if (password.Length > 50)
            {
                await MostrarDialogo("Error de Longitud", $"La contraseña no puede exceder los 50 caracteres. (Actual: {password.Length})");
                return;
            }

            if (usuarios.Any(u => u.Nombre.Equals(nombre, StringComparison.OrdinalIgnoreCase)))
            {
                await MostrarDialogo("Error", "Ese usuario ya existe.");
                return;
            }

            var nuevo_usuario = new Usuario
            {
                Nombre = nombre,
                Password = password
            };

            usuarios.Add(nuevo_usuario);
            lista_guardada();

            await MostrarDialogo("Éxito", "Usuario creado correctamente.");
            LimpiarCampos();
        }

        private void Volver_Click(object sender, RoutedEventArgs e)
        {
            var ventanaLogin = new VentanaLogin();
            ventanaLogin.Activate();
            this.Close();
        }

        public void lista_guardada()
        {
            string texto = JsonConvert.SerializeObject(usuarios);
            File.WriteAllText(rutaArchivo, texto);
        }

        private async Task MostrarDialogo(string titulo, string contenido)
        {
            await new ContentDialog
            {
                Title = titulo,
                Content = contenido,
                CloseButtonText = "Ok",
                XamlRoot = this.Content.XamlRoot
            }.ShowAsync();
        }
    }
}