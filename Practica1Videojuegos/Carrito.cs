using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;

namespace Practica1Videojuegos
{
    /// <summary>Una línea del carrito: un juego añadido.</summary>
    public record LineaCarrito(int JuegoId, string Titulo, string Plataforma, decimal Precio)
    {
        private static readonly CultureInfo Euros = CultureInfo.GetCultureInfo("es-ES");

        /// <summary>Precio con formato de euros, para mostrarlo en la lista.</summary>
        public string PrecioTexto => Precio.ToString("C", Euros);
    }

    /// <summary>
    /// Carrito de la compra de la sesión. Avisa de los cambios para que la Home
    /// y la ventana Carrito actualicen el contador y el total.
    /// </summary>
    public class Carrito : INotifyPropertyChanged
    {
        private static readonly CultureInfo Euros = CultureInfo.GetCultureInfo("es-ES");

        /// <summary>Juegos añadidos, en el orden en que se añadieron.</summary>
        public ObservableCollection<LineaCarrito> Lineas { get; } = new();

        /// <summary>Número de juegos en el carrito.</summary>
        public int Cantidad => Lineas.Count;

        /// <summary>Suma de los precios de los juegos del carrito.</summary>
        public decimal Total => Lineas.Sum(l => l.Precio);

        /// <summary>Total con formato de euros.</summary>
        public string TotalTexto => Total.ToString("C", Euros);

        public event PropertyChangedEventHandler? PropertyChanged;

        public Carrito()
        {
            Lineas.CollectionChanged += (s, e) =>
            {
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Cantidad)));
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Total)));
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(TotalTexto)));
            };
        }

        public void Agregar(LineaCarrito linea) => Lineas.Add(linea);

        public void Quitar(LineaCarrito linea) => Lineas.Remove(linea);

        public void Vaciar() => Lineas.Clear();
    }
}
