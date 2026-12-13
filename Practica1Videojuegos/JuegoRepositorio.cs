using System.IO;
using MySql.Data.MySqlClient;

namespace Practica1Videojuegos
{
    /// <summary>
    /// Acceso a la tabla Juegos. Usa la conexión centralizada de <see cref="DatabaseHelper"/>.
    /// </summary>
    public static class JuegoRepositorio
    {
        /// <summary>Carpeta donde están las carátulas (se copia junto al ejecutable).</summary>
        public static readonly string CarpetaCaratulas = Path.Combine(AppContext.BaseDirectory, "img");

        /// <summary>
        /// Devuelve todos los juegos ordenados por título.
        /// Lanza <see cref="MySqlException"/> si la base de datos no está disponible.
        /// </summary>
        public static List<Juego> ObtenerJuegos()
        {
            var juegos = new List<Juego>();

            using MySqlConnection conexion = DatabaseHelper.AbrirConexion();
            const string sql = "SELECT id, titulo, plataforma, precio, caratula FROM Juegos ORDER BY titulo";
            using var comando = new MySqlCommand(sql, conexion);
            using MySqlDataReader lector = comando.ExecuteReader();

            while (lector.Read())
            {
                string? caratula = lector.IsDBNull(4) ? null : lector.GetString(4);
                juegos.Add(new Juego(
                    lector.GetInt32(0),
                    lector.GetString(1),
                    lector.GetString(2),
                    lector.GetDecimal(3),
                    caratula is null ? null : Path.Combine(CarpetaCaratulas, caratula)));
            }
            return juegos;
        }
    }
}
