using iTextSharp.text;
using iTextSharp.text.pdf;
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
using iTextSharp.text;
using iTextSharp.text.pdf;

// To learn more about WinUI, the WinUI project structure,Luis Francisco Hernandez Arriaga 2026163
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace PIA2
{
    /// <summary>
    /// An empty window that can be used on its own or navigated to within a Frame.
    /// </summary>
    /// 
    public sealed partial class VentanaInv : Window
    {
        private List<Producto> inventario = new();
        private string archivoInventario = @"C:\Users\Paco Arriaga\Downloads\inventario_mangas.json";
        private int nextId = 1;

        public VentanaInv()
        {
            this.InitializeComponent();
            CargarInventario();
            ActualizarLista();
            LimpiarCampos_Click(null, null);
        }


        private void CargarInventario()
        {
            if (File.Exists(archivoInventario))
            {
                string json = File.ReadAllText(archivoInventario);
                inventario = JsonConvert.DeserializeObject<List<Producto>>(json) ?? new List<Producto>();
                nextId = inventario.Any() ? inventario.Max(p => p.IdProducto) + 1 : 1;
            }
        }

        private void GuardarInventario()
        {
            string json = JsonConvert.SerializeObject(inventario);
            File.WriteAllText(archivoInventario, json);
        }

        private void ActualizarLista()
        {
            ListaInventario.ItemsSource = null;
            ListaInventario.ItemsSource = inventario.OrderBy(p => p.IdProducto);
        }


        private async void GuardarProducto_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(NombreTextBox.Text) ||
                !double.TryParse(PrecioTextBox.Text, out double precio) || precio <= 0 ||
                !int.TryParse(UnidadesTextBox.Text, out int unidades) || unidades < 0)
            {
                await MostrarDialogo("Error", "Verifica que Nombre, Precio (> 0) y Unidades (>= 0) sean correctos.");
                return;
            }

            string nombre = NombreTextBox.Text.Trim();
            string descripcion = DescTextBox.Text ?? string.Empty; 


            if (nombre.Length > 100)
            {
                await MostrarDialogo("Error de Longitud", $"El Nombre del producto no puede exceder los 100 caracteres. (Actual: {nombre.Length})");
                return;
            }

            if (precio > 5000)
            {
                await MostrarDialogo("Error de Límite", "El Precio del producto no puede exceder $5,000.00.");
                return;
            }

            if (unidades > 100)
            {
                await MostrarDialogo("Error de Stock", "No se pueden registrar más de 100 unidades en stock para un producto.");
                return;
            }

            if (descripcion.Length > 500)
            {
                await MostrarDialogo("Error de Longitud", $"La Descripción no puede exceder los 500 caracteres. (Actual: {descripcion.Length})");
                return;
            }


            if (int.TryParse(IDTextBox.Text, out int idExistente))
            {
                var productoExistente = inventario.FirstOrDefault(p => p.IdProducto == idExistente);
                if (productoExistente != null)
                {
                    productoExistente.Nombre = nombre;
                    productoExistente.Precio = precio;
                    productoExistente.UnidadesDisponibles = unidades;
                    productoExistente.DescripcionCorta = descripcion;
                    await MostrarDialogo("Éxito", $"Producto ID {idExistente} actualizado.");
                }
            }
            else
            {
                var nuevoProducto = new Producto
                {
                    IdProducto = nextId++,
                    Nombre = nombre,
                    Precio = precio,
                    UnidadesDisponibles = unidades,
                    DescripcionCorta = descripcion
                };
                inventario.Add(nuevoProducto);
                await MostrarDialogo("Éxito", $"Producto '{nuevoProducto.Nombre}' agregado.");
            }

            GuardarInventario();
            ActualizarLista();
            LimpiarCampos_Click(null, null);
        }

        private async void EliminarProducto_Click(object sender, RoutedEventArgs e)
        {
            if (ListaInventario.SelectedItem is Producto producto)
            {
                var confirmDialog = new ContentDialog
                {
                    Title = "Confirmar",
                    Content = $"¿Eliminar '{producto.Nombre}'?",
                    PrimaryButtonText = "Sí",
                    CloseButtonText = "Cancelar",
                    XamlRoot = this.Content.XamlRoot
                };

                var resultado = await confirmDialog.ShowAsync();
                if (resultado == ContentDialogResult.Primary)
                {
                    inventario.Remove(producto);
                    GuardarInventario();
                    ActualizarLista();
                    LimpiarCampos_Click(null, null);
                    await MostrarDialogo("Éxito", "Producto eliminado.");
                }
            }
            else
            {
                await MostrarDialogo("Aviso", "Selecciona un producto para eliminar.");
            }
        }

        private void ListaInventario_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ListaInventario.SelectedItem is Producto producto)
            {
                IDTextBox.Text = producto.IdProducto.ToString();
                NombreTextBox.Text = producto.Nombre;
                PrecioTextBox.Text = producto.Precio.ToString();
                UnidadesTextBox.Text = producto.UnidadesDisponibles.ToString();
                DescTextBox.Text = producto.DescripcionCorta;
            }
        }

        private void LimpiarCampos_Click(object sender, RoutedEventArgs e)
        {
            IDTextBox.Text = string.Empty;
            NombreTextBox.Text = string.Empty;
            PrecioTextBox.Text = string.Empty;
            UnidadesTextBox.Text = string.Empty;
            DescTextBox.Text = string.Empty;
            ListaInventario.SelectedIndex = -1;
        }

        private void Volver_Click(object sender, RoutedEventArgs e)
        {
            var mainWindow = new MainWindow();
            mainWindow.Activate();
            this.Close();
        }

        private async void Exportar_inventario_Click(object sender, RoutedEventArgs e)
        {
            if (inventario == null || inventario.Count == 0)
            {
                await MostrarDialogo("Sin datos", "No hay productos para exportar.");
                return;
            }
            FileStream fs = new FileStream(@"C:\Users\Paco Arriaga\Downloads\PDF_INVENTARIO.pdf", FileMode.Create);
            Document doc = new Document(PageSize.LETTER, 5, 5, 7, 7);
            PdfWriter pw = PdfWriter.GetInstance(doc, fs);
            doc.Open();
            doc.AddAuthor("EquipoProgra");
            doc.AddTitle("PDF INVENTARIO");
            iTextSharp.text.Font standarFont = new iTextSharp.text.Font(iTextSharp.text.Font.FontFamily.HELVETICA, 8, iTextSharp.text.Font.NORMAL, BaseColor.BLACK);
            doc.Add(new Paragraph("INVENTARIO"));
            doc.Add(Chunk.NEWLINE);
            PdfPTable tabla = new PdfPTable(5);
            tabla.WidthPercentage = 100;
            PdfPCell columna_id = new PdfPCell(new Phrase("Numero de producto", standarFont));
            columna_id.BorderWidth = 0;
            columna_id.BorderWidthBottom = 0.75f;

            PdfPCell columna_nombre = new PdfPCell(new Phrase("Nombre", standarFont));
            columna_nombre.BorderWidth = 0;
            columna_nombre.BorderWidthBottom = 0.75f;

            PdfPCell columna_precio = new PdfPCell(new Phrase("Precio", standarFont));
            columna_precio.BorderWidth = 0;
            columna_precio.BorderWidthBottom = 0.75f;

            PdfPCell columna_unidades = new PdfPCell(new Phrase("Unidades disponibles", standarFont));
            columna_unidades.BorderWidth = 0;
            columna_unidades.BorderWidthBottom = 0.75f;

            PdfPCell columna_descripcion = new PdfPCell(new Phrase("Descripción", standarFont));
            columna_descripcion.BorderWidth = 0;
            columna_descripcion.BorderWidthBottom = 0.75f;

            tabla.AddCell(columna_id);
            tabla.AddCell(columna_nombre);
            tabla.AddCell(columna_precio);
            tabla.AddCell(columna_unidades);
            tabla.AddCell(columna_descripcion);

            foreach (var dato in inventario)
            {
                columna_id = new PdfPCell(new Phrase(dato.IdProducto.ToString(), standarFont));
                columna_id.BorderWidth = 0;

                columna_nombre = new PdfPCell(new Phrase(dato.Nombre, standarFont));
                columna_nombre.BorderWidth = 0;

                columna_precio = new PdfPCell(new Phrase(dato.Precio.ToString(), standarFont));
                columna_precio.BorderWidth = 0;

                columna_unidades = new PdfPCell(new Phrase(dato.UnidadesDisponibles.ToString(), standarFont));
                columna_unidades.BorderWidth = 0;

                columna_descripcion = new PdfPCell(new Phrase(dato.DescripcionCorta, standarFont));
                columna_descripcion.BorderWidth = 0;

                tabla.AddCell(columna_id);
                tabla.AddCell(columna_nombre);
                tabla.AddCell(columna_precio);
                tabla.AddCell(columna_unidades);
                tabla.AddCell(columna_descripcion);
            }
            doc.Add(tabla);
            doc.Close();
            pw.Close();
            await MostrarDialogo("PDF CREADO", "INVENTARIO EXPORTADO CORRECTAMENTE.");
        }

        private async Task MostrarDialogo(string titulo, string contenido)
        {
            await new ContentDialog
            {
                Title = titulo,
                Content = contenido,
                CloseButtonText = "OK",
                XamlRoot = this.Content.XamlRoot
            }.ShowAsync();
        }
    }
}