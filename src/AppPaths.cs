using System;
using System.IO;

namespace ReNombra
{
    /// <summary>Carpeta de datos del programa en %AppData%\ReNombra.
    /// El proyecto se llamo RenombraViva hasta v1.2.0: si existe la carpeta
    /// anterior y la nueva no, se copia su contenido (perfiles e historial)
    /// para no perder nada con el cambio de nombre.</summary>
    internal static class AppPaths
    {
        private static string? _baseDir;

        public static string BaseDir => _baseDir ??= Resolve();

        private static string Resolve()
        {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            string current = Path.Combine(appData, "ReNombra");
            string legacy = Path.Combine(appData, "RenombraViva");
            try
            {
                if (!Directory.Exists(current) && Directory.Exists(legacy))
                {
                    Directory.CreateDirectory(current);
                    foreach (string file in Directory.GetFiles(legacy, "*", SearchOption.AllDirectories))
                    {
                        string rel = Path.GetRelativePath(legacy, file);
                        string dest = Path.Combine(current, rel);
                        Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
                        File.Copy(file, dest, overwrite: false);
                    }
                }
            }
            catch
            {
                // Si la migracion falla, se empieza de cero en la carpeta nueva.
            }
            return current;
        }
    }
}
