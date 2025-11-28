using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Navigation;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Threading.Tasks;
using System.Xml;
using Windows.Foundation;
using Windows.Foundation.Collections;
using Newtonsoft.Json;
using iTextSharp.text;
using iTextSharp.text.pdf;

// To learn more about WinUI, the WinUI project structure, Luis Francisco Hernandez Arriaga 2026163
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace PIA2
{
    /// <summary>
    /// An empty window that can be used on its own or navigated to within a Frame.
    /// </summary>

    public class Producto
    {
        public int IdProducto { get; set; }
        public string Nombre { get; set; }
        public double Precio { get; set; }
        public int UnidadesDisponibles { get; set; }
        public string DescripcionCorta { get; set; }

        public override string ToString()
        {
            string stockDisplay = UnidadesDisponibles > 0 ? $"Stock: {UnidadesDisponibles}" : "¡AGOOTADO, No Disponible!";
            return $"{Nombre} - ${Precio:N2} ({stockDisplay})";
        }
    }

    public class Compra
    {
        public int CompraID { get; set; }      
        public string Producto { get; set; }
        public int Cantidad { get; set; }
        public double PrecioTotal { get; set; }
        public DateTime FechaCompra { get; set; }

        public override string ToString()
        {
            return $"[{FechaCompra:dd/MM/yy HH:mm}] {Producto} x{Cantidad} - ${PrecioTotal:N2}";
        }
    }

    public class Usuario
    {
        public string Nombre { get; set; }
        public string Password { get; set; }
    }

    public sealed partial class MainWindow : Window
    {
        private List<Producto> productos = new();
        private List<Compra> carrito = new();
        private List<Compra> historialCompras = new();
        private bool historialVistaLimpia = false;

        private string archivoInventario = @"C:\Users\Paco Arriaga\Downloads\inventario_mangas.json";
        private string archivoHistorial = @"C:\Users\Paco Arriaga\Downloads\historial_compras.json";

        public MainWindow()
        {
            InitializeComponent();
            this.Title = "Tienda de Mangas";
            CargarProductosDesdeInventario();
            CargarHistorial();
            ActualizarListaProductos();
            MenuInicio_Click(null, null);
        }
        
        private void CargarProductosDesdeInventario()
        {
            productos = new List<Producto>();

            if (File.Exists(archivoInventario))
            {
                try
                {
                    string json = File.ReadAllText(archivoInventario);
                    var inventarioCargado = JsonConvert.DeserializeObject<List<Producto>>(json) ?? new List<Producto>();

                    productos = inventarioCargado;

                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Nose carga inventario: {ex.Message}");
                    productos = new List<Producto>();
                }
            }
        }

        private void GuardarInventarioActualizado()
        {
            try
            {
                List<Producto> inventarioCompleto;
                if (File.Exists(archivoInventario))
                {
                    string jsonExistente = File.ReadAllText(archivoInventario);
                    inventarioCompleto = JsonConvert.DeserializeObject<List<Producto>>(jsonExistente) ??
                        new List<Producto>();
                }
                else
                {
                    inventarioCompleto = new List<Producto>();
                }


                foreach (var itemComprado in carrito)
                {
                    var productoInventario = inventarioCompleto.FirstOrDefault(p => p.Nombre == itemComprado.Producto);

                    if (productoInventario != null)
                    {
                        productoInventario.UnidadesDisponibles -= itemComprado.Cantidad;

                        if (productoInventario.UnidadesDisponibles < 0)
                        {
                            productoInventario.UnidadesDisponibles = 0;
                        }
                    }
                }

                string json = JsonConvert.SerializeObject(inventarioCompleto);
                File.WriteAllText(archivoInventario, json);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error al guardar el inventario: {ex.Message}");
            }
        }

        private void CargarHistorial()
        {
            if (File.Exists(archivoHistorial))
            {
                try
                {
                    string json = File.ReadAllText(archivoHistorial);
                    historialCompras = JsonConvert.DeserializeObject<List<Compra>>(json) ?? new List<Compra>();
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error al abrr historial: {ex.Message}");
                    historialCompras = new List<Compra>();
                }
            }
        }

        private void GuardarHistorial()
        {
            try
            {
                string json = JsonConvert.SerializeObject(historialCompras);
                File.WriteAllText(archivoHistorial, json);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error al guardar historial: {ex.Message}");
            }
        }


        private void AbrirVentanaLogin_Click(object sender, RoutedEventArgs e)
        {
            var ventanaLogin = new VentanaLogin();
            ventanaLogin.Activate();
            this.Close();
        }

        private void ActualizarListaProductos(IEnumerable<Producto> productosAMostrar = null)
        {
            var listaFinal = productosAMostrar ?? productos;

            ListaProductos.ItemsSource = null;
            ListaProductos.ItemsSource = listaFinal.OrderBy(p => p.IdProducto).ToList();
        }

        private void BotonAlternarFiltro_Click(object sender, RoutedEventArgs e)
        {
            if (PanelFiltros.Visibility == Visibility.Visible)
            {
                PanelFiltros.Visibility = Visibility.Collapsed;

                BotonQuitarFiltro_Click(null, null);
            }
            else
            {
                PanelFiltros.Visibility = Visibility.Visible;
            }
        }

        private async void BotonFiltroPrecio_Click(object sender, RoutedEventArgs e)
        {
            string minText = PrecioMinimoTextBox.Text.Trim();
            string maxText = PrecioMaximoTextBox.Text.Trim();

            bool minOk = double.TryParse(minText, out double precioMin);
            if (string.IsNullOrWhiteSpace(minText))
            {
                precioMin = 0;
                minOk = true;
            }

            bool maxOk = double.TryParse(maxText, out double precioMax);
            if (string.IsNullOrWhiteSpace(maxText))
            {
                precioMax = double.MaxValue;
                maxOk = true;
            }

            if (!minOk || !maxOk || (precioMin > precioMax))
            {
                await MostrarDialogo("Error de Filtro", "Verifica el rango de precios. Los valores deben ser numéricos y el Mínimo no debe ser mayor al Máximo.");
                return;
            }

            var inventarioFiltrado = productos
    .Where(p => p.Precio >= precioMin && p.Precio <= precioMax)
    .OrderBy(p => p.IdProducto)
    .ToList();

            ActualizarListaProductos(inventarioFiltrado);

            if (!inventarioFiltrado.Any())
            {
                await MostrarDialogo("Filtro Aplicado", "No se encontraron productos en el rango de precios especificado.");
            }
        }

        private void BotonQuitarFiltro_Click(object sender, RoutedEventArgs e)
        {
            PrecioMinimoTextBox.Text = string.Empty;
            PrecioMaximoTextBox.Text = string.Empty;
            ActualizarListaProductos(); 
        }

        private void ActualizarTicket(List<Compra> compras)
        {
            TicketListView.ItemsSource = null;
            TicketListView.ItemsSource = compras;
        }

        private void MenuInicio_Click(object sender, RoutedEventArgs e)
        {
            ListaProductos.Visibility = Visibility.Visible;
            BotonAgregarCarrito.Visibility = Visibility.Visible;
            BotonAlternarFiltro.Visibility = Visibility.Visible;
            OcultarColumna2();
        }

        private void MenuHistorial_Click(object sender, RoutedEventArgs e)//para ocultar los botones
        {
                ListaProductos.Visibility = Visibility.Collapsed;
                BotonAgregarCarrito.Visibility = Visibility.Collapsed;
                PanelFiltros.Visibility = Visibility.Collapsed;
                BotonAlternarFiltro.Visibility = Visibility.Collapsed;


                TituloCarrito.Visibility = Visibility.Collapsed;
                TicketListView.Visibility = Visibility.Collapsed;
                BotonVerCarrito.Visibility = Visibility.Collapsed;
                BotonCancelarCompra.Visibility = Visibility.Collapsed;

                TituloHistorial.Visibility = Visibility.Visible;
                HistorialListView.Visibility = Visibility.Visible;
                BotonExportarHistorial.Visibility = Visibility.Visible;
            BotonLimpiarVistaHistorial.Visibility = Visibility.Visible;
            HistorialListView.ItemsSource = historialCompras;
            if (historialVistaLimpia)
            {
                HistorialListView.ItemsSource = null;
            }
            else
            {
                if (historialCompras.Any())
                {
                    var ultimaCompra = historialCompras.OrderByDescending(h => h.FechaCompra).Take(1).ToList();
                    HistorialListView.ItemsSource = ultimaCompra;
                }
                else
                {
                    HistorialListView.ItemsSource = null;
                }
            }
        }

        private void BotonAbrirCarrito_Click(object sender, RoutedEventArgs e)
        {
            if (TituloCarrito.Visibility == Visibility.Visible)
            {
                OcultarColumna2();
                ListaProductos.Visibility = Visibility.Visible;
                BotonAgregarCarrito.Visibility = Visibility.Visible;
                return;
            }

            ListaProductos.Visibility = Visibility.Visible;
            BotonAgregarCarrito.Visibility = Visibility.Visible;

            TituloHistorial.Visibility = Visibility.Collapsed;
            HistorialListView.Visibility = Visibility.Collapsed;
            BotonExportarHistorial.Visibility = Visibility.Collapsed;

            TituloCarrito.Visibility = Visibility.Visible;
            TicketListView.Visibility = Visibility.Visible;
            BotonVerCarrito.Visibility = Visibility.Visible;
            BotonCancelarCompra.Visibility = Visibility.Visible;
        }

        private async void MenuTop10_Click(object sender, RoutedEventArgs e)
        {
            ListaProductos.Visibility = Visibility.Collapsed;
            BotonAgregarCarrito.Visibility = Visibility.Collapsed;
            OcultarColumna2();

            string topText = "Top 3 mangas semanal:\n1. One Punch Man Vol. 34 (Autor: ONE, Murata Yuusuke) \n2. Chainsaw Man Vol. 21\n3. Death Note Black Edition";
            await MostrarDialogo("Top Semanal", topText);

            MenuInicio_Click(null, null);
        }

        private void OcultarColumna2()
        {
            TituloCarrito.Visibility = Visibility.Collapsed;
            TicketListView.Visibility = Visibility.Collapsed;
            BotonVerCarrito.Visibility = Visibility.Collapsed;
            BotonCancelarCompra.Visibility = Visibility.Collapsed;

            TituloHistorial.Visibility = Visibility.Collapsed;
            HistorialListView.Visibility = Visibility.Collapsed;
            BotonExportarHistorial.Visibility = Visibility.Collapsed;

            BotonLimpiarVistaHistorial.Visibility = Visibility.Collapsed;
        }
            

        private async void BotonAgregarCarrito_Click(object sender, RoutedEventArgs e)
        {
            if (ListaProductos.SelectedIndex == -1)
            {
                await MostrarDialogo("Aviso", "Selecciona un manga para agregar al carrito.");
                return;
            }

            var producto = ListaProductos.SelectedItem as Producto;
            if (producto.UnidadesDisponibles <= 0)
            {
                await MostrarDialogo("Producto agotado", $"El producto '{producto.Nombre}' no tiene unidades disponibles.");
                return;
            }

            TextBox inputCantidad = new TextBox { PlaceholderText = "Cantidad", Margin = new Thickness(0, 10, 0, 0) };
            var cantidadDialog = new ContentDialog
            {
                Title = $"¿Cuantas unidades '{producto.Nombre}' deseas agregar?",
                Content = inputCantidad,
                PrimaryButtonText = "Agregar",
                CloseButtonText = "Cancelar",
                XamlRoot = this.Content.XamlRoot
            };

            var resultado = await cantidadDialog.ShowAsync();
            if (resultado == ContentDialogResult.Primary && int.TryParse(inputCantidad.Text, out int cantidad) && cantidad > 0)
            {
                int stockRestante = producto.UnidadesDisponibles - carrito.Where(c => c.Producto == producto.Nombre).Sum(c => c.Cantidad);

                if (cantidad > stockRestante)
                {
                    await MostrarDialogo("Error de Stock", $"Solo quedan {stockRestante} unidades de {producto.Nombre} disponibles para comprar.");
                    return;
                }

                var itemExistente = carrito.FirstOrDefault(c => c.Producto == producto.Nombre);
                if (itemExistente != null)
                {
                    itemExistente.Cantidad += cantidad;
                    itemExistente.PrecioTotal += producto.Precio * cantidad;
                }
                else
                {
                    carrito.Add(new Compra
                    {
                        Producto = producto.Nombre,
                        Cantidad = cantidad,
                        PrecioTotal = producto.Precio * cantidad,
                        FechaCompra = DateTime.Now
                    });
                }

                TicketListView.ItemsSource = null;
                TicketListView.ItemsSource = carrito;

                await MostrarDialogo("Agregado al carrito", $"{producto.Nombre} x{cantidad} agregado correctamente.");

                BotonAbrirCarrito_Click(null, null);
            }
            else if (resultado == ContentDialogResult.Primary)
            {
                await MostrarDialogo("Error", "Ingresa una cantidad válida y mayor a cero.");
            }
        }

        private async void BotonVerCarrito_Click(object sender, RoutedEventArgs e)
        {
            if (carrito.Count == 0)
            {
                await MostrarDialogo("Carrito vacío", "No se tiene productos en el carrito.");
                return;
            }

            double subtotal = carrito.Sum(c => c.PrecioTotal);
            StackPanel contentPanel = new StackPanel();

            foreach (var item in carrito)
            {
                contentPanel.Children.Add(new TextBlock
                {
                    Text = item.ToString(),
                    Margin = new Thickness(0, 0, 0, 2),
                    FontWeight = Microsoft.UI.Text.FontWeights.SemiBold
                });
            }

            contentPanel.Children.Add(new Border
            {
                Height = 1,
                Background = new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.Black),
                Margin = new Thickness(0, 5, 0, 5)
            });

            contentPanel.Children.Add(new TextBlock
            {
                Text = $"Subtotal: ${subtotal:N2}",
                FontSize = 16,
                FontWeight = Microsoft.UI.Text.FontWeights.Bold
            });


            var resumenDialog = new ContentDialog
            {
                Title = "Resumen de Compra",
                Content = contentPanel,
                PrimaryButtonText = "Confirmar Compra",
                CloseButtonText = "Cancelar",
                XamlRoot = this.Content.XamlRoot
            };

            var resultado = await resumenDialog.ShowAsync();
            if (resultado == ContentDialogResult.Primary)
            {
                int ultimoID = historialCompras.Count > 0 ? historialCompras.Max(h => h.CompraID) : 0;
                int nuevoID = ultimoID + 1;

                foreach (var producto in carrito)
                {
                    producto.CompraID = nuevoID;
                }

                historialCompras.AddRange(new List<Compra>(carrito));
                GuardarHistorial();

                GuardarInventarioActualizado();
                historialVistaLimpia = false;

                ActualizarTicket(new List<Compra>(carrito));
                carrito.Clear();
                TicketListView.ItemsSource = null;

                CargarProductosDesdeInventario();
                ActualizarListaProductos();

                await MostrarDialogo("Compra realizada", "Tu compra se ha completado con éxito.");
                MenuInicio_Click(null, null);
            }

        }

        private async void BotonCancelarCompra_Click(object sender, RoutedEventArgs e)
        {
            if (carrito.Count == 0)
            {
                await MostrarDialogo("Aviso", "El carrito está vacío.");
                return;
            }

            var confirmDialog = new ContentDialog
            {
                Title = "¿Estás seguro que deseas cancelar la compra y vaciar el carrito?",
                Content = "Se eliminarán todos los productos agregados",
                PrimaryButtonText = "Sí, Vaciar",
                CloseButtonText = "No, seguir comprando",
                XamlRoot = this.Content.XamlRoot
            };

            var resultado = await confirmDialog.ShowAsync();
            if (resultado == ContentDialogResult.Primary)
            {
                carrito.Clear();
                TicketListView.ItemsSource = null;
                await MostrarDialogo("Cancelado", "El carrito se vacio.");

                MenuInicio_Click(null, null);
            }
        }

        
        private void BotonLimpiarVistaHistorial_Click(object sender, RoutedEventArgs e)
        {
            HistorialListView.ItemsSource = null;
            historialVistaLimpia = true; 
        }

        private async void BotonHistorial_click(object sender, RoutedEventArgs e)
        {
            HistorialListView.ItemsSource = null;
            historialVistaLimpia = true;

            if (historialCompras == null || historialCompras.Count == 0)
            {
                await MostrarDialogo("Sin datos", "No hay historial de compras para exportar.");
                return;
            }

            var exportDialog = new ContentDialog
            {
                Title = "¿Qué deseas exportar?",
                Content = "Selecciona si deseas exportar solamente la última compra o todo el historial completo.",
                PrimaryButtonText = "Exportar Última Compra",
                SecondaryButtonText = "Exportar Todo el Historial",
                CloseButtonText = "Cancelar",
                XamlRoot = this.Content.XamlRoot
            };

            var resultado = await exportDialog.ShowAsync();
            if (resultado == ContentDialogResult.None)
            {
                return;
            }

            List<Compra> comprasAExportar = new List<Compra>();
            string tituloPDF = "";

            if (resultado == ContentDialogResult.Primary)
            {
                var ultimaCompraId = historialCompras.Max(h => h.CompraID);

                comprasAExportar = historialCompras
                    .Where(h => h.CompraID == ultimaCompraId)
                    .ToList();

                tituloPDF = "RESUMEN DE ÚLTIMA COMPRA";
            }
            else if (resultado == ContentDialogResult.Secondary)
            {
                comprasAExportar = historialCompras;
                tituloPDF = "HISTORIAL COMPLETO DE COMPRAS";
            }

           
            FileStream fs = new FileStream(@"C:\Users\Paco Arriaga\Downloads\PDF_HISTORIAL.pdf", FileMode.Create);
            Document doc = new Document(PageSize.LETTER, 5, 5, 7, 7);
            PdfWriter pw = PdfWriter.GetInstance(doc, fs);
            doc.Open();
            doc.AddAuthor("EquipoProgra");
            doc.AddTitle(tituloPDF);

            iTextSharp.text.Font standarFont =
                new iTextSharp.text.Font(iTextSharp.text.Font.FontFamily.HELVETICA, 8, iTextSharp.text.Font.NORMAL, BaseColor.BLACK);

            doc.Add(new Paragraph(tituloPDF));
            doc.Add(Chunk.NEWLINE);

            PdfPTable tabla = new PdfPTable(4);
            tabla.WidthPercentage = 100;

            tabla.AddCell(new PdfPCell(new Phrase("Producto", standarFont)) { BorderWidthBottom = 0.75f });
            tabla.AddCell(new PdfPCell(new Phrase("Cantidad", standarFont)) { BorderWidthBottom = 0.75f });
            tabla.AddCell(new PdfPCell(new Phrase("Precio total", standarFont)) { BorderWidthBottom = 0.75f });
            tabla.AddCell(new PdfPCell(new Phrase("Fecha", standarFont)) { BorderWidthBottom = 0.75f });

            foreach (var dato in comprasAExportar)
            {
                tabla.AddCell(new PdfPCell(new Phrase(dato.Producto, standarFont)) { BorderWidth = 0 });
                tabla.AddCell(new PdfPCell(new Phrase(dato.Cantidad.ToString(), standarFont)) { BorderWidth = 0 });
                tabla.AddCell(new PdfPCell(new Phrase(dato.PrecioTotal.ToString("N2"), standarFont)) { BorderWidth = 0 });
                tabla.AddCell(new PdfPCell(new Phrase(dato.FechaCompra.ToString(), standarFont)) { BorderWidth = 0 });
            }

            doc.Add(tabla);
            doc.Close();
            pw.Close();

            await MostrarDialogo("PDF CREADO", "HISTORIAL DE COMPRAS EXPORTADO CORRECTAMENTE.");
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