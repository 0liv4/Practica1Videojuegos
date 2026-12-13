using System.Globalization;
using System.Speech.Recognition;
using System.Speech.Synthesis;

namespace Practica1Videojuegos
{
    /// <summary>Texto reconocido por el micrófono y su confianza.</summary>
    public class VozReconocidaEventArgs : EventArgs
    {
        public string Texto { get; }
        public float Confianza { get; }

        public VozReconocidaEventArgs(string texto, float confianza)
        {
            Texto = texto;
            Confianza = confianza;
        }
    }

    /// <summary>
    /// Canal de voz de la interfaz natural con System.Speech (UD2, apartado 2.8.2):
    /// reconoce frases de una gramática cerrada en español (speech-to-text)
    /// y responde con voz sintetizada (text-to-speech). No conoce el catálogo:
    /// solo entrega el texto reconocido al gestor de órdenes.
    /// </summary>
    public sealed class ServicioVoz : IDisposable
    {
        /// <summary>Confianza mínima para aceptar una orden (los resultados dudosos se descartan).</summary>
        public const float ConfianzaMinima = 0.6f;

        /// <summary>
        /// Confianza mínima para «buscar» + título. Es menor porque los títulos en inglés se reconocen
        /// peor (UD2 2.6.2) y la frase tiene que empezar por «buscar», así que es difícil confundirla.
        /// </summary>
        public const float ConfianzaMinimaBusqueda = 0.4f;

        private static readonly CultureInfo Espanol = new("es-ES");

        private readonly SpeechRecognitionEngine reconocedor;
        private readonly SpeechSynthesizer sintetizador = new();
        private bool hablando;
        private DateTime finHabla = DateTime.MinValue;

        /// <summary>Se ha reconocido una frase de la gramática con suficiente confianza.</summary>
        public event EventHandler<VozReconocidaEventArgs>? Reconocida;

        /// <summary>Se ha oído algo que no es ninguna orden (o con poca confianza). Incluye lo entendido.</summary>
        public event EventHandler<string>? NoReconocida;

        /// <summary>Indica si el micrófono está escuchando.</summary>
        public bool Escuchando { get; private set; }

        /// <summary>Comprueba si Windows tiene instalado el reconocedor de voz en español.</summary>
        public static bool HayReconocedorEspanol() =>
            SpeechRecognitionEngine.InstalledRecognizers().Any(r => r.Culture.Name == Espanol.Name);

        public ServicioVoz()
        {
            reconocedor = new SpeechRecognitionEngine(Espanol);
            reconocedor.SetInputToDefaultAudioDevice();
            reconocedor.SpeechRecognized += Reconocedor_SpeechRecognized;
            reconocedor.SpeechRecognitionRejected += Reconocedor_SpeechRecognitionRejected;

            // Voz española para las respuestas (Helena en Windows), algo más rápida de lo normal
            var voz = sintetizador.GetInstalledVoices(Espanol).FirstOrDefault(v => v.Enabled);
            if (voz?.VoiceInfo.Name is string nombreVoz) sintetizador.SelectVoice(nombreVoz);
            sintetizador.Rate = 1;
            sintetizador.SpeakStarted += (s, e) => hablando = true;
            sintetizador.SpeakCompleted += (s, e) => { hablando = false; finHabla = DateTime.Now; };
        }

        /// <summary>
        /// Carga la gramática: las órdenes fijas y, para buscar, cada prefijo seguido de un título.
        /// </summary>
        public void CargarGramatica(IEnumerable<string> ordenes, IEnumerable<string> prefijosBusqueda, IEnumerable<string> titulos)
        {
            var gramaticas = new List<Grammar>
            {
                new(new GrammarBuilder(new Choices(ordenes.Distinct().ToArray())) { Culture = Espanol }) { Name = "ordenes" }
            };

            string[] listaTitulos = titulos.Where(t => t.Length > 0).Distinct().ToArray();
            if (listaTitulos.Length > 0)
            {
                var busqueda = new GrammarBuilder(new Choices(prefijosBusqueda.ToArray())) { Culture = Espanol };
                busqueda.Append(new Choices(listaTitulos));
                gramaticas.Add(new Grammar(busqueda) { Name = "buscar" });
            }

            if (!Escuchando)
            {
                AplicarGramaticas(gramaticas);
                return;
            }

            // Si ya está escuchando, se cambia la gramática en un punto seguro del reconocedor
            void AlActualizar(object? s, RecognizerUpdateReachedEventArgs e)
            {
                reconocedor.RecognizerUpdateReached -= AlActualizar;
                AplicarGramaticas(gramaticas);
            }
            reconocedor.RecognizerUpdateReached += AlActualizar;
            reconocedor.RequestRecognizerUpdate();
        }

        private void AplicarGramaticas(IEnumerable<Grammar> gramaticas)
        {
            reconocedor.UnloadAllGrammars();
            foreach (Grammar g in gramaticas) reconocedor.LoadGrammar(g);
        }

        /// <summary>Empieza a escuchar de forma continua.</summary>
        public void Iniciar()
        {
            if (Escuchando) return;
            reconocedor.RecognizeAsync(RecognizeMode.Multiple);
            Escuchando = true;
        }

        /// <summary>Deja de escuchar.</summary>
        public void Detener()
        {
            if (!Escuchando) return;
            reconocedor.RecognizeAsyncCancel();
            Escuchando = false;
        }

        /// <summary>Responde con voz sin bloquear la interfaz; corta lo que se estuviera diciendo.</summary>
        public void Decir(string texto)
        {
            sintetizador.SpeakAsyncCancelAll();
            sintetizador.SpeakAsync(texto);
        }

        // El audio se oyó mientras la aplicación hablaba: es nuestra propia voz, no el usuario
        private bool EsNuestraVoz(RecognitionResult resultado) =>
            hablando || (resultado.Audio != null && resultado.Audio.StartTime < finHabla.AddMilliseconds(300));

        private void Reconocedor_SpeechRecognized(object? sender, SpeechRecognizedEventArgs e)
        {
            if (EsNuestraVoz(e.Result)) return;

            float minima = e.Result.Grammar?.Name == "buscar" ? ConfianzaMinimaBusqueda : ConfianzaMinima;
            if (e.Result.Confidence < minima)
                NoReconocida?.Invoke(this, e.Result.Text);   // dudoso: se descarta, pero se avisa (nunca fallar en silencio)
            else
                Reconocida?.Invoke(this, new VozReconocidaEventArgs(e.Result.Text, e.Result.Confidence));
        }

        // Se ha oído una frase que no encaja en la gramática
        private void Reconocedor_SpeechRecognitionRejected(object? sender, SpeechRecognitionRejectedEventArgs e)
        {
            if (EsNuestraVoz(e.Result)) return;
            // Los ruidos muy cortos no cuentan como un intento de orden
            if (e.Result.Audio != null && e.Result.Audio.Duration < TimeSpan.FromMilliseconds(400)) return;
            NoReconocida?.Invoke(this, e.Result.Text);
        }

        public void Dispose()
        {
            Detener();
            reconocedor.Dispose();
            sintetizador.Dispose();
        }
    }
}
