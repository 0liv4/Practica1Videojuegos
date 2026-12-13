using System.Globalization;
using System.Text;

namespace Practica1Videojuegos
{
    /// <summary>
    /// Gestor de órdenes de la interfaz natural (UD2, apartados 2.8.1 y 2.15).
    /// Todos los canales (voz, y en el futuro gestos o RA) terminan en el mismo método
    /// <see cref="EjecutarOrden"/>, así añadir un canal nuevo no obliga a cambiar la lógica.
    /// Las órdenes se guardan en una tabla (palabras clave → acción) y no en una cadena de if.
    /// </summary>
    public class GestorOrdenes
    {
        private record Orden(string Clave, string ClaveNormalizada, Action<string> Accion);

        private readonly List<Orden> ordenes = new();

        /// <summary>
        /// Registra una orden: las palabras que la activan (con sinónimos) y la acción que ejecuta.
        /// La acción recibe el resto del texto («buscar elden ring» → "elden ring").
        /// </summary>
        public void Registrar(Action<string> accion, params string[] claves)
        {
            foreach (string clave in claves)
                ordenes.Add(new Orden(clave, Normalizar(clave), accion));
        }

        /// <summary>Palabras clave registradas, tal como se pronuncian (para la gramática de voz).</summary>
        public IEnumerable<string> Claves => ordenes.Select(o => o.Clave);

        /// <summary>
        /// Busca la orden que corresponde al texto y ejecuta su acción.
        /// Devuelve false si el texto no corresponde a ninguna orden.
        /// </summary>
        public bool EjecutarOrden(string texto)
        {
            string t = Normalizar(texto);

            // Primero las claves más largas: «añadir al carrito» antes que «añadir»
            foreach (Orden orden in ordenes.OrderByDescending(o => o.ClaveNormalizada.Length))
            {
                if (t == orden.ClaveNormalizada || t.StartsWith(orden.ClaveNormalizada + " "))
                {
                    orden.Accion(t[orden.ClaveNormalizada.Length..].Trim());
                    return true;
                }
            }
            return false;
        }

        /// <summary>Minúsculas, sin tildes y sin signos de puntuación (2.8).</summary>
        public static string Normalizar(string texto)
        {
            var sb = new StringBuilder();
            foreach (char c in texto.ToLowerInvariant().Normalize(NormalizationForm.FormD))
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;   // quita tildes
                sb.Append(char.IsLetterOrDigit(c) ? c : ' ');
            }
            return string.Join(' ', sb.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
        }
    }
}
