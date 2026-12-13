using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using Catalogo.Componentes;
using MySql.Data.MySqlClient;

namespace Practica1Videojuegos
{
    public partial class MainWindow : Window
    {
        private static readonly CultureInfo Euros = CultureInfo.GetCultureInfo("es-ES");
        private static readonly string[] PrefijosBusqueda = { "buscar", "busca" };
        private const string TextoAyuda =
            "Puedes decir: siguiente, anterior, buscar y el título, añadir al carrito, ver carrito, cerrar carrito, vaciar carrito o actualizar.";

        private readonly Carrito carrito = new();
        private readonly List<TarjetaJuego> tarjetas = new();
        private readonly GestorOrdenes gestor = new();
        private int indiceSeleccionado = -1;
        private VentanaCarrito? ventanaCarrito;
        private ServicioVoz? voz;
        private Action? accionPendiente;   // acción que espera un «sí» (confirmación según el riesgo)

        public MainWindow()
        {
            InitializeComponent();
            carrito.PropertyChanged += Carrito_PropertyChanged;
            RegistrarOrdenes();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e) => CargarCatalogo();

        // ───────────────────────── Catálogo ─────────────────────────

        /// <summary>Carga los juegos de la base de datos y crea una TarjetaJuego por cada uno.</summary>
        private void CargarCatalogo()
        {
            panelJuegos.Children.Clear();
            tarjetas.Clear();
            indiceSeleccionado = -1;

            List<Juego> juegos;
            try
            {
                juegos = JuegoRepositorio.ObtenerJuegos();
            }
            catch (MySqlException)
            {
                MostrarMensajeCatalogo("No se ha podido conectar con la base de datos.\nCompruebe que el servicio de MySQL está iniciado y pulse «Actualizar».");
                return;
            }

            foreach (Juego juego in juegos)
            {
                var tarjeta = new TarjetaJuego
                {
                    JuegoId = juego.Id,
                    Titulo = juego.Titulo,
                    Plataforma = juego.Plataforma,
                    Precio = juego.Precio,
                    Caratula = juego.Caratula
                };
                tarjeta.AgregadoAlCarrito += Tarjeta_AgregadoAlCarrito;   // el catálogo se suscribe al evento del componente
                tarjeta.VerDetalle += Tarjeta_VerDetalle;
                panelJuegos.Children.Add(tarjeta);
                tarjetas.Add(tarjeta);
            }

            MostrarMensajeCatalogo(juegos.Count == 0 ? "No hay juegos en la base de datos." : null);
            ActualizarGramaticaVoz();
        }

        private void MostrarMensajeCatalogo(string? mensaje)
        {
            txtMensajeCatalogo.Text = mensaje ?? string.Empty;
            txtMensajeCatalogo.Visibility = mensaje is null ? Visibility.Collapsed : Visibility.Visible;
        }

        private void BtnActualizar_Click(object sender, RoutedEventArgs e) => CargarCatalogo();

        // ───────────────────────── Carrito ─────────────────────────

        // Acción asociada al evento AgregadoAlCarrito de cada tarjeta
        private void Tarjeta_AgregadoAlCarrito(object? sender, CarritoEventArgs e)
        {
            carrito.Agregar(new LineaCarrito(e.JuegoId, e.Titulo, e.Plataforma, e.Precio));
        }

        private void Tarjeta_VerDetalle(object? sender, EventArgs e)
        {
            if (sender is not TarjetaJuego t) return;
            MessageBox.Show(this, $"{t.Titulo}\nPlataforma: {t.Plataforma}\nPrecio: {t.Precio.ToString("C", Euros)}",
                "Detalle del juego", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        // Contador y total de la cabecera
        private void Carrito_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            txtContadorCarrito.Text = carrito.Cantidad.ToString();
            txtTotalCarrito.Text = carrito.TotalTexto;
        }

        private void BtnCarrito_Click(object sender, RoutedEventArgs e) => AbrirCarrito();

        private void AbrirCarrito()
        {
            if (ventanaCarrito is { IsLoaded: true })
            {
                ventanaCarrito.Activate();
                return;
            }
            ventanaCarrito = new VentanaCarrito(carrito) { Owner = this };
            ventanaCarrito.Closed += (s, e) => ventanaCarrito = null;
            ventanaCarrito.Show();
        }

        // ───────────────────────── Interfaz natural: tabla de órdenes (UD2 2.8.1 y 2.15) ─────────────────────────

        // Cada orden: sus palabras clave (con sinónimos) y la acción del catálogo que ejecuta
        private void RegistrarOrdenes()
        {
            gestor.Registrar(_ => MoverSeleccion(+1), "siguiente", "siguiente juego", "adelante");
            gestor.Registrar(_ => MoverSeleccion(-1), "anterior", "juego anterior", "atrás");
            gestor.Registrar(Buscar, PrefijosBusqueda);
            gestor.Registrar(_ => AnadirSeleccionadoAlCarrito(), "añadir al carrito", "añadir");
            gestor.Registrar(_ => VerCarrito(), "ver carrito", "abrir carrito");
            gestor.Registrar(_ => { ventanaCarrito?.Close(); Responder("Carrito cerrado."); }, "cerrar carrito");
            gestor.Registrar(_ => PedirConfirmacionVaciar(), "vaciar carrito");
            gestor.Registrar(_ => Confirmar(true), "sí", "confirmar");
            gestor.Registrar(_ => Confirmar(false), "no", "cancelar");
            gestor.Registrar(_ => ActualizarPorVoz(), "actualizar", "actualizar catálogo");
            gestor.Registrar(_ => Responder(TextoAyuda), "ayuda");
        }

        private void MoverSeleccion(int paso)
        {
            if (tarjetas.Count == 0) { Responder("No hay juegos en el catálogo."); return; }
            int nuevo = indiceSeleccionado < 0 ? 0 : (indiceSeleccionado + paso + tarjetas.Count) % tarjetas.Count;
            Seleccionar(nuevo);
            TarjetaJuego t = tarjetas[nuevo];
            Responder($"{t.Titulo}, {t.Plataforma}, {t.Precio.ToString("C", Euros)}.");
        }

        private void Buscar(string titulo)
        {
            int i = tarjetas.FindIndex(t => FraseHablable(t.Titulo) == GestorOrdenes.Normalizar(titulo));
            if (i < 0) { Responder($"No encuentro {titulo}."); return; }
            Seleccionar(i);
            Responder($"Encontrado: {tarjetas[i].Titulo}, {tarjetas[i].Precio.ToString("C", Euros)}.");
        }

        private void AnadirSeleccionadoAlCarrito()
        {
            if (indiceSeleccionado < 0) { Responder("Primero elige un juego: di siguiente o buscar y el título."); return; }
            TarjetaJuego t = tarjetas[indiceSeleccionado];
            t.AgregarAlCarrito();   // lanza el mismo evento AgregadoAlCarrito que el botón de la tarjeta
            Responder($"{t.Titulo} añadido al carrito. Llevas {carrito.Cantidad} {(carrito.Cantidad == 1 ? "juego" : "juegos")}, total {carrito.TotalTexto}.");
        }

        private void VerCarrito()
        {
            AbrirCarrito();
            Responder(carrito.Cantidad == 0
                ? "El carrito está vacío."
                : $"Tienes {carrito.Cantidad} {(carrito.Cantidad == 1 ? "juego" : "juegos")} en el carrito, total {carrito.TotalTexto}.");
        }

        // Vaciar borra datos: se pide confirmación explícita (UD2 2.5.1)
        private void PedirConfirmacionVaciar()
        {
            if (carrito.Cantidad == 0) { Responder("El carrito ya está vacío."); return; }
            accionPendiente = () => { carrito.Vaciar(); Responder("Carrito vaciado."); };
            Responder($"¿Seguro que quieres vaciar el carrito con {carrito.Cantidad} juegos? Di sí o no.");
        }

        private void Confirmar(bool aceptar)
        {
            if (accionPendiente is null) { Responder("No hay nada que confirmar."); return; }
            Action accion = accionPendiente;
            accionPendiente = null;
            if (aceptar) accion();
            else Responder("De acuerdo, no hago nada.");
        }

        private void ActualizarPorVoz()
        {
            CargarCatalogo();
            if (tarjetas.Count > 0) Seleccionar(0);
            Responder($"Catálogo actualizado: {tarjetas.Count} juegos.");
        }

        // ───────────────────────── Interfaz natural: canal de voz ─────────────────────────

        private void BtnVoz_Click(object sender, RoutedEventArgs e)
        {
            if (voz is { Escuchando: true })
            {
                voz.Detener();
                MostrarEstadoVoz("Voz desactivada", "#FFFFFF");
                btnVoz.Content = "🎤 Activar voz";
                return;
            }

            if (!ServicioVoz.HayReconocedorEspanol())
            {
                MessageBox.Show(this, "Windows no tiene instalado el reconocedor de voz en español.",
                    "Interfaz por voz", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                if (voz is null)
                {
                    voz = new ServicioVoz();
                    voz.Reconocida += (s, ev) => Dispatcher.Invoke(() => VozReconocida(ev));
                    voz.NoReconocida += (s, texto) => Dispatcher.Invoke(() => InteraccionNoReconocida(texto));
                    ActualizarGramaticaVoz();
                }
                voz.Iniciar();
                MostrarEstadoVoz("🎙 Micrófono activo: di una orden", "#7CFC9A");
                btnVoz.Content = "🔇 Desactivar voz";
                if (indiceSeleccionado < 0 && tarjetas.Count > 0) Seleccionar(0);
                Responder("Te escucho. Di ayuda para oír las órdenes.");
            }
            catch (Exception ex) when (ex is InvalidOperationException or ArgumentException or PlatformNotSupportedException)
            {
                voz?.Dispose();
                voz = null;
                MessageBox.Show(this, "No se ha podido iniciar el reconocimiento de voz.\n" +
                    "Compruebe que hay un micrófono conectado.\n\n" + ex.Message,
                    "Interfaz por voz", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        // La gramática cerrada se forma con las claves del gestor y los títulos del catálogo
        private void ActualizarGramaticaVoz() =>
            voz?.CargarGramatica(
                gestor.Claves.Except(PrefijosBusqueda),
                PrefijosBusqueda,
                tarjetas.Select(t => FraseHablable(t.Titulo)));

        // TC 01 / TC 02: se indica lo reconocido y el gestor ejecuta la acción en el catálogo
        private void VozReconocida(VozReconocidaEventArgs e)
        {
            MostrarEstadoVoz($"✔ Has dicho: «{e.Texto}» ({e.Confianza:P0})", "#7CFC9A");
            if (!gestor.EjecutarOrden(e.Texto))
                InteraccionNoReconocida(e.Texto);
        }

        // TC 03: interacción no reconocida → se avisa, no se ejecuta nada y la aplicación sigue funcionando
        // (no se muestra lo que «creyó oír» el reconocedor: con poca confianza ese texto no es fiable y confunde)
        private void InteraccionNoReconocida(string texto)
        {
            MostrarEstadoVoz("✖ Interacción no reconocida", "#FF6B81");
            Responder("Interacción no reconocida. Di ayuda para oír las órdenes.");
        }

        // Respuesta multimodal: el mismo texto en pantalla y hablado (UD2 2.7)
        private void Responder(string texto)
        {
            txtRespuestaVoz.Text = "🔊 " + texto;
            voz?.Decir(texto);
        }

        private void MostrarEstadoVoz(string texto, string color)
        {
            txtEstadoVoz.Text = texto;
            txtEstadoVoz.Foreground = (Brush)new BrushConverter().ConvertFromString(color)!;
        }

        // Resalta la tarjeta elegida y la hace visible
        private void Seleccionar(int indice)
        {
            if (indiceSeleccionado >= 0 && indiceSeleccionado < tarjetas.Count)
                tarjetas[indiceSeleccionado].Seleccionada = false;

            indiceSeleccionado = indice;
            tarjetas[indice].Seleccionada = true;
            tarjetas[indice].BringIntoView();
        }

        // «Beyond: Two Souls» → «beyond two souls»; «Cyberpunk 2077» → «cyberpunk» (solo letras, se pronuncia mejor)
        private static string FraseHablable(string titulo) =>
            string.Join(' ', GestorOrdenes.Normalizar(titulo).Split(' ').Where(p => p.All(char.IsLetter)));

        // ───────────────────────── Sesión ─────────────────────────

        private void BtnCerrarSesion_Click(object sender, RoutedEventArgs e)
        {
            // Abre de nuevo la ventana de Login y cierra el catálogo
            LoginWindow ventanaLogin = new LoginWindow();
            ventanaLogin.Show();
            this.Close();
        }

        private void Window_Closed(object? sender, EventArgs e)
        {
            voz?.Dispose();   // libera el micrófono
            voz = null;
        }
    }
}
