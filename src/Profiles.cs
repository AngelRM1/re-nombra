using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace ReNombra
{
    /// <summary>Un perfil guarda el patron completo (todos los ajustes de la
    /// ventana) con un nombre, para reutilizarlo sin armarlo de nuevo.
    /// Vive en %AppData%\ReNombra\perfiles\*.json</summary>
    public sealed class ProfileData
    {
        public string Name { get; set; } = "";
        public int BaseSource { get; set; }
        public string BaseText { get; set; } = "Archivo";
        public int SeparatorIndex { get; set; }
        public int Kind { get; set; }
        public long StartNumber { get; set; } = 1;
        public string StartText { get; set; } = "";
        public string StartAlpha { get; set; } = "A";
        public long Step { get; set; } = 1;
        public int Digits { get; set; }
        public bool Lower { get; set; }
        public string Find { get; set; } = "";
        public string Replace { get; set; } = "";
        public bool MatchCase { get; set; }
        public string Prefix { get; set; } = "";
        public string Suffix { get; set; } = "";
        public string AfterText { get; set; } = "";
        public int CaseMode { get; set; }
        public bool CleanSpaces { get; set; }
        public bool CleanAccents { get; set; }
        public bool SpacesToDash { get; set; }
        public bool RemoveStrange { get; set; }
        public int ExtMode { get; set; }
        public string ExtText { get; set; } = "";
        public bool AddDate { get; set; }
        public int DateKind { get; set; }
        public int DateFormat { get; set; }
        public int DatePos { get; set; }
        public int MetaMode { get; set; }
        public bool ModeCopy { get; set; }
        public bool DestAuto { get; set; } = true;
        public string DestPath { get; set; } = "";
        public string ImportPath { get; set; } = "";
    }

    public static class ProfileStore
    {
        public static string Folder => Path.Combine(AppPaths.BaseDir, "perfiles");

        private static string FileFor(string name)
        {
            foreach (char c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '_');
            return Path.Combine(Folder, name + ".json");
        }

        public static List<string> ListNames()
        {
            var names = new List<string>();
            try
            {
                if (!Directory.Exists(Folder)) return names;
                foreach (string f in Directory.GetFiles(Folder, "*.json"))
                    names.Add(Path.GetFileNameWithoutExtension(f));
            }
            catch { }
            names.Sort(StringComparer.OrdinalIgnoreCase);
            return names;
        }

        public static void Save(ProfileData profile)
        {
            Directory.CreateDirectory(Folder);
            string json = JsonSerializer.Serialize(profile, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(FileFor(profile.Name), json);
        }

        public static ProfileData? Load(string name)
        {
            try
            {
                string json = File.ReadAllText(FileFor(name));
                return JsonSerializer.Deserialize<ProfileData>(json);
            }
            catch { return null; }
        }

        public static void Delete(string name)
        {
            try { File.Delete(FileFor(name)); }
            catch { }
        }
    }
}
