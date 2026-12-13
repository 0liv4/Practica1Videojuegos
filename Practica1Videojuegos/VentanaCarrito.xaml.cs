using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;

namespace Practica1Videojuegos
{
    /// <summary>
    /// Ventana Carrito: lista de juegos añadidos, total y opciones de quitar un juego o vaciar el carrito.
    /// </summary>
    public partial class VentanaCarrito : Window
    {
        private readonly Carrito carrito;

        public VentanaCarrito(Carrito carrito)
        {
            InitializeComponent();
            this.carrito = carrito;
            DataContext = carrito;   // la lista, el total y la cantidad se actualizan solos (binding)

            carrito.PropertyChanged += Carrito_PropertyChanged;
            Closed += (s, e) => carrito.PropertyChanged -= Carrito_PropertyChanged;   // 3.8.5: darse de baja
            ActualizarEstado();
        }

        private void Carrito_PropertyChanged(object? sender, PropertyChangedEventArgs e) => ActualizarEstado();

        private void ActualizarEstado()
        {
            bool vacio = carrito.Cantidad == 0;
            txtVacio.Visibility = vacio ? Visibility.Visible : Visibility.Collapsed;
            btnVaciar.IsEnabled = !vacio;
        }

        private void BtnQuitar_Click(object sender, RoutedEventArgs e)
        {
            if (((Button)sender).Tag is LineaCarrito linea)
                carrito.Quitar(linea);
        }

        private void BtnVaciar_Click(object sender, RoutedEventArgs e) => carrito.Vaciar();

        private void BtnCerrar_Click(object sender, RoutedEventArgs e) => Close();
    }
}
