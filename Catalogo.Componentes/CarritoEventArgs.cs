namespace Catalogo.Componentes
{
    /// <summary>
    /// Datos del evento <see cref="TarjetaJuego.AgregadoAlCarrito"/>:
    /// el juego que se quiere añadir al carrito (apartado 3.8.3).
    /// </summary>
    public class CarritoEventArgs : EventArgs
    {
        /// <summary>Identificador del juego en la base de datos.</summary>
        public int JuegoId { get; }

        /// <summary>Título del juego.</summary>
        public string Titulo { get; }

        /// <summary>Plataforma del juego.</summary>
        public string Plataforma { get; }

        /// <summary>Precio del juego en euros.</summary>
        public decimal Precio { get; }

        public CarritoEventArgs(int juegoId, string titulo, string plataforma, decimal precio)
        {
            JuegoId = juegoId;
            Titulo = titulo;
            Plataforma = plataforma;
            Precio = precio;
        }
    }
}
