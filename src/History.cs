using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace ReNombra
{
    /// <summary>Historial persistente de operaciones: cada vez que se aplica un
    /// renombrado o una copia queda registrado en %AppData%\ReNombra\
    /// historial.json, asi se puede deshacer aunque se cierre el programa.
    /// Se guardan las ultimas 20 operaciones.</summary>
    public sealed class HistoryItem
    {
        public string From { get; set; } = "";
        public string To { get; set; } = "";
        public bool WasCopy { get; set; }
    }

    public sealed class HistoryRecord
    {
        public string Id { get; set; } = "";
        public DateTime When { get; set; }
        public string Mode { get; set; } = "";
        public bool Undone { get; set; }
        public List<HistoryItem> Items { get; set; } = new();
    }

    public static class HistoryStore
    {
        public static string FilePath => Path.Combine(AppPaths.BaseDir, "historial.json");

        private const int MaxRecords = 20;

        public static List<HistoryRecord> LoadAll()
        {
            try
            {
                if (!File.Exists(FilePath)) return new List<HistoryRecord>();
                return JsonSerializer.Deserialize<List<HistoryRecord>>(File.ReadAllText(FilePath))
                    ?? new List<HistoryRecord>();
            }
            catch { return new List<HistoryRecord>(); }
        }

        private static void SaveAll(List<HistoryRecord> records)
        {
            try
            {
                string? dir = Path.GetDirectoryName(FilePath);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                string json = JsonSerializer.Serialize(records, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(FilePath, json);
            }
            catch { }
        }

        public static HistoryRecord Append(string mode, List<HistoryItem> items)
        {
            var records = LoadAll();
            var rec = new HistoryRecord
            {
                Id = Guid.NewGuid().ToString("N"),
                When = DateTime.Now,
                Mode = mode,
                Items = items,
            };
            records.Insert(0, rec);
            if (records.Count > MaxRecords) records.RemoveRange(MaxRecords, records.Count - MaxRecords);
            SaveAll(records);
            return rec;
        }

        public static HistoryRecord? Find(string id)
            => LoadAll().FirstOrDefault(r => r.Id == id);

        /// <summary>Deshace una operacion: un renombrado vuelve a su nombre
        /// original y una copia se borra. Devuelve (revertidos, errores).</summary>
        public static (int Ok, int Fail) UndoRecord(HistoryRecord rec)
        {
            int ok = 0, fail = 0;
            foreach (var item in rec.Items.AsEnumerable().Reverse())
            {
                try
                {
                    if (item.WasCopy)
                    {
                        if (File.Exists(item.To)) File.Delete(item.To);
                        ok++;
                    }
                    else if (File.Exists(item.To) && !File.Exists(item.From))
                    {
                        File.Move(item.To, item.From);
                        ok++;
                    }
                    else if (File.Exists(item.From) && !File.Exists(item.To))
                    {
                        ok++; // ya estaba deshecho
                    }
                    else fail++;
                }
                catch { fail++; }
            }
            if (fail == 0)
            {
                var records = LoadAll();
                var stored = records.FirstOrDefault(r => r.Id == rec.Id);
                if (stored != null)
                {
                    stored.Undone = true;
                    rec.Undone = true;
                    SaveAll(records);
                }
            }
            return (ok, fail);
        }

        public static void Clear() => SaveAll(new List<HistoryRecord>());
    }
}
