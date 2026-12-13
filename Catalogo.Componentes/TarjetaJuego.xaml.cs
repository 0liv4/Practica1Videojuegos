using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Catalogo.Componentes
{
    /// <summary>
    /// Tarjeta reutilizable que muestra un videojuego del catálogo: carátula, título,
    /// plataforma y precio, con un botón «Añadir al carrito».
    /// </summary>
    [DefaultEvent(nameof(AgregadoAlCarrito))]
    [DefaultProperty(nameof(Titulo))]
    public partial class TarjetaJuego : UserControl
    {
        private static readonly CultureInfo Euros = CultureInfo.GetCultureInfo("es-ES");

        public TarjetaJuego()
        {
            InitializeComponent();
            ActualizarPrecio();
            ActualizarCaratula();
        }

        // ───────────────────────── Propiedades (3.6) ─────────────────────────

        /// <summary>Identifica la propiedad de dependencia <see cref="JuegoId"/>.</summary>
        public static readonly DependencyProperty JuegoIdProperty =
            DependencyProperty.Register(nameof(JuegoId), typeof(int), typeof(TarjetaJuego),
                new PropertyMetadata(0));

        /// <summary>Identificador del juego en la base de datos.</summary>
        [Category("Catálogo")]
        [Description("Identificador del juego en la tabla Juegos. Por defecto, 0.")]
        public int JuegoId
        {
            get => (int)GetValue(JuegoIdProperty);
            set => SetValue(JuegoIdProperty, value);
        }

        /// <summary>Identifica la propiedad de dependencia <see cref="Titulo"/>.</summary>
        public static readonly DependencyProperty TituloProperty =
            DependencyProperty.Register(nameof(Titulo), typeof(string), typeof(TarjetaJuego),
                new PropertyMetadata("Sin título", (d, e) => ((TarjetaJuego)d).ActualizarCaratula()),
                valor => valor is string);   // nunca null

        /// <summary>Título del videojuego.</summary>
        [Category("Catálogo")]
        [Description("Título del videojuego que muestra la tarjeta.")]
        public string Titulo
        {
            get => (string)GetValue(TituloProperty);
            set => SetValue(TituloProperty, value ?? string.Empty);
        }

        /// <summary>Identifica la propiedad de dependencia <see cref="Plataforma"/>.</summary>
        public static readonly DependencyProperty PlataformaProperty =
            DependencyProperty.Register(nameof(Plataforma), typeof(string), typeof(TarjetaJuego),
                new PropertyMetadata("PC"));

        /// <summary>Plataforma del videojuego.</summary>
        [Category("Catálogo")]
        [Description("Plataforma del videojuego (PC, PS5, Nintendo Switch…). Por defecto, PC.")]
        public string Plataforma
        {
            get => (string)GetValue(PlataformaProperty);
            set => SetValue(PlataformaProperty, value ?? string.Empty);
        }

        /// <summary>Identifica la propiedad de dependencia <see cref="Precio"/>.</summary>
        public static readonly DependencyProperty PrecioProperty =
            DependencyProperty.Register(nameof(Precio), typeof(decimal), typeof(TarjetaJuego),
                new PropertyMetadata(0m, (d, e) => ((TarjetaJuego)d).ActualizarPrecio()),
                valor => valor is decimal p && p >= 0);   // 3.6.4: el precio no puede ser negativo

        /// <summary>Precio en euros. Con 0 se muestra «Gratis».</summary>
        [Category("Catálogo")]
        [Description("Precio en euros. No puede ser negativo; con 0 se muestra «Gratis».")]
        public decimal Precio
        {
            get => (decimal)GetValue(PrecioProperty);
            set => SetValue(PrecioProperty, value);
        }

        /// <summary>Identifica la propiedad de dependencia <see cref="Caratula"/>.</summary>
        public static readonly DependencyProperty CaratulaProperty =
            DependencyProperty.Register(nameof(Caratula), typeof(string), typeof(TarjetaJuego),
                new PropertyMetadata(null, (d, e) => ((TarjetaJuego)d).ActualizarCaratula()));

        /// <summary>Ruta del archivo de imagen de la carátula.</summary>
        [Category("Catálogo")]
        [Description("Ruta de la imagen de la carátula. Si no existe, se muestra una carátula genérica.")]
        public string? Caratula
        {
            get => (string?)GetValue(CaratulaProperty);
            set => SetValue(CaratulaProperty, value);
        }

        /// <summary>Identifica la propiedad de dependencia <see cref="Seleccionada"/>.</summary>
        public static readonly DependencyProperty SeleccionadaProperty =
            DependencyProperty.Register(nameof(Seleccionada), typeof(bool), typeof(TarjetaJuego),
                new PropertyMetadata(false, (d, e) => ((TarjetaJuego)d).ActualizarSeleccion()));

        /// <summary>Indica si la tarjeta está resaltada (por ejemplo, al navegar por voz).</summary>
        [Category("Catálogo")]
        [Description("Resalta la tarjeta con un borde de color. Por defecto, false.")]
        public bool Seleccionada
        {
            get => (bool)GetValue(SeleccionadaProperty);
            set => SetValue(SeleccionadaProperty, value);
        }

        // ───────────────────────── Eventos (3.8) ─────────────────────────

        /// <summary>Se produce al pulsar «Añadir al carrito».</summary>
        [Category("Catálogo")]
        [Description("Se produce al pulsar «Añadir al carrito». Incluye los datos del juego.")]
        public event EventHandler<CarritoEventArgs>? AgregadoAlCarrito;

        /// <summary>Se produce al pulsar sobre la carátula.</summary>
        [Category("Catálogo")]
        [Description("Se produce al pulsar sobre la carátula para ver el detalle del juego.")]
        public event EventHandler? VerDetalle;

        /// <summary>Lanza el evento <see cref="AgregadoAlCarrito"/>.</summary>
        protected virtual void OnAgregadoAlCarrito(CarritoEventArgs e) => AgregadoAlCarrito?.Invoke(this, e);

        /// <summary>Lanza el evento <see cref="VerDetalle"/>.</summary>
        protected virtual void OnVerDetalle(EventArgs e) => VerDetalle?.Invoke(this, e);

        // ───────────────────────── Métodos públicos ─────────────────────────

        /// <summary>
        /// Añade el juego al carrito: lanza <see cref="AgregadoAlCarrito"/> con los datos del juego.
        /// Lo usa el botón de la tarjeta y también se puede llamar desde la aplicación (por ejemplo, por voz).
        /// </summary>
        public void AgregarAlCarrito() =>
            OnAgregadoAlCarrito(new CarritoEventArgs(JuegoId, Titulo, Plataforma, Precio));

        // Los clics de los controles internos se reenvían como eventos propios (3.8.4)
        private void BtnCarrito_Click(object sender, RoutedEventArgs e) => AgregarAlCarrito();

        private void Caratula_MouseLeftButtonUp(object sender, MouseButtonEventArgs e) => OnVerDetalle(EventArgs.Empty);

        // ───────────────────────── Lógica interna ─────────────────────────

        private void ActualizarPrecio() =>
            txtPrecio.Text = Precio == 0 ? "Gratis" : Precio.ToString("C", Euros);

        private void ActualizarSeleccion() =>
            bordeTarjeta.BorderBrush = Seleccionada
                ? new SolidColorBrush(Color.FromRgb(0xFF, 0x4D, 0x6D))
                : new SolidColorBrush(Color.FromArgb(0x25, 0xFF, 0xFF, 0xFF));

        // Carga la imagen si el archivo existe; si no, muestra la carátula genérica con las iniciales
        private void ActualizarCaratula()
        {
            txtIniciales.Text = Iniciales(Titulo);

            BitmapImage? imagen = null;
            if (!string.IsNullOrWhiteSpace(Caratula) && File.Exists(Caratula))
            {
                try
                {
                    imagen = new BitmapImage();
                    imagen.BeginInit();
                    imagen.CacheOption = BitmapCacheOption.OnLoad;   // no deja el archivo bloqueado
                    imagen.UriSource = new Uri(Path.GetFullPath(Caratula));
                    imagen.EndInit();
                    imagen.Freeze();
                }
                catch (Exception ex) when (ex is IOException or NotSupportedException or UriFormatException)
                {
                    imagen = null;   // imagen dañada: se usa la genérica
                }
            }

            imgCaratula.Background = imagen is null ? null : new ImageBrush(imagen) { Stretch = Stretch.UniformToFill };
            imgCaratula.Visibility = imagen is null ? Visibility.Collapsed : Visibility.Visible;
        }

        private static string Iniciales(string titulo) =>
            string.Concat(titulo.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                                .Where(p => char.IsLetterOrDigit(p[0]))
                                .Take(2)
                                .Select(p => char.ToUpper(p[0])));
    }
}
