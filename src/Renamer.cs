using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace ReNombra
{
    /// <summary>
    /// Logica pura del renombrado, sin Windows Forms: se puede probar sola.
    /// Patron final: {NombreBase}{Separador}{Incremento}{.extension}
    /// Si el nombre base queda vacio, el nombre es solo el incremento.
    /// La extension original siempre se conserva.
    /// </summary>
    public static class Renamer
    {
        public enum IncrementKind { Numeric, Roman, Alphabet }

        public const long RomanMin = 1;
        public const long RomanMax = 3999;

        // ---- Numeros romanos (1..3999) ----

        public static string ToRoman(long value)
        {
            if (value < RomanMin || value > RomanMax)
                throw new ArgumentOutOfRangeException(nameof(value), "El numero romano solo llega de 1 (I) a 3999 (MMMCMXCIX).");
            var map = new (long Value, string Symbol)[]
            {
                (1000, "M"), (900, "CM"), (500, "D"), (400, "CD"),
                (100, "C"), (90, "XC"), (50, "L"), (40, "XL"),
                (10, "X"), (9, "IX"), (5, "V"), (4, "IV"), (1, "I"),
            };
            var sb = new StringBuilder();
            foreach (var (v, s) in map)
            {
                while (value >= v) { sb.Append(s); value -= v; }
            }
            return sb.ToString();
        }

        public static bool TryParseRoman(string? text, out long value)
        {
            value = 0;
            if (string.IsNullOrWhiteSpace(text)) return false;
            text = text.Trim().ToUpperInvariant();
            var map = new System.Collections.Generic.Dictionary<char, int>
            {
                ['I'] = 1, ['V'] = 5, ['X'] = 10, ['L'] = 50,
                ['C'] = 100, ['D'] = 500, ['M'] = 1000,
            };
            long total = 0;
            int prev = 0;
            for (int i = text.Length - 1; i >= 0; i--)
            {
                if (!map.TryGetValue(text[i], out int cur)) return false;
                if (cur < prev) total -= cur;
                else { total += cur; prev = cur; }
            }
            // Aceptar solo si al volver a convertirlo da el mismo texto (evita "IIII", "VV", etc.)
            if (total < RomanMin || total > RomanMax) return false;
            if (!string.Equals(ToRoman(total), text, StringComparison.Ordinal)) return false;
            value = total;
            return true;
        }

        // ---- Abecedario estilo Excel: A=1, Z=26, AA=27, AB=28, ... ----

        public static string ToAlphabet(long value)
        {
            if (value < 1) throw new ArgumentOutOfRangeException(nameof(value), "El abecedario empieza en 1 (A).");
            var sb = new StringBuilder();
            while (value > 0)
            {
                value--;
                sb.Insert(0, (char)('A' + (value % 26)));
                value /= 26;
            }
            return sb.ToString();
        }

        public static bool TryParseAlphabet(string? text, out long value)
        {
            value = 0;
            if (string.IsNullOrWhiteSpace(text)) return false;
            text = text.Trim().ToUpperInvariant();
            long total = 0;
            foreach (char c in text)
            {
                if (c < 'A' || c > 'Z') return false;
                total = total * 26 + (c - 'A' + 1);
                if (total > 1_000_000) return false;
            }
            value = total;
            return true;
        }

        // ---- Incremento ----

        /// <summary>Formatea el valor del incremento segun su tipo.</summary>
        public static string FormatIncrement(IncrementKind kind, long value, int digits, bool lowerCase)
        {
            string text = kind switch
            {
                IncrementKind.Numeric => digits > 0 && value >= 0
                    ? value.ToString().PadLeft(digits, '0')
                    : value.ToString(),
                IncrementKind.Roman => ToRoman(value),
                IncrementKind.Alphabet => ToAlphabet(value),
                _ => value.ToString(),
            };
            return lowerCase && kind != IncrementKind.Numeric ? text.ToLowerInvariant() : text;
        }

        /// <summary>Valida el valor inicial segun el tipo. Devuelve el error o null si esta bien.</summary>
        public static string? ValidateStart(IncrementKind kind, long value)
        {
            return kind switch
            {
                IncrementKind.Numeric => value < 0 ? "El inicio numerico no puede ser negativo." : null,
                IncrementKind.Roman => value < RomanMin || value > RomanMax
                    ? $"El inicio romano debe estar entre 1 (I) y 3999 (MMMCMXCIX)." : null,
                IncrementKind.Alphabet => value < 1 ? "El inicio del abecedario debe ser A o mayor." : null,
                _ => null,
            };
        }

        // ---- Nombre completo ----

        /// <summary>Quita del nombre base los caracteres que Windows no permite en un archivo.
        /// La lista es la de Windows, escrita a mano: en Linux Path.GetInvalidFileNameChars
        /// no incluye ':' o '\', asi que no se puede depender de el.</summary>
        public static string SanitizeBaseName(string? baseName)
        {
            if (string.IsNullOrWhiteSpace(baseName)) return string.Empty;
            const string windowsInvalid = "<>:\"/\\|?*";
            var sb = new StringBuilder();
            foreach (char c in baseName.Trim())
            {
                if (c < 32) continue;
                if (windowsInvalid.IndexOf(c) >= 0) continue;
                sb.Append(c);
            }
            return sb.ToString().Trim();
        }

        /// <summary>Arma el nombre nuevo (sin carpeta): base + separador + incremento + extension.</summary>
        public static string BuildNewName(string baseName, string separator, string increment, string extension)
        {
            string name = string.IsNullOrEmpty(baseName) ? increment : baseName + separator + increment;
            return name + extension;
        }

        /// <summary>Nombre de la carpeta automatica para el modo copia.</summary>
        public static string AutoFolderName(DateTime when)
            => "Renombrados_" + when.ToString("yyyyMMdd_HHmmss");

        // ---- Editar el nombre (v1.1.0) ----

        public enum CaseMode { None, Upper, Lower, Title }

        /// <summary>Cambia mayusculas/minusculas. Titulo pone en mayuscula la primera letra de cada palabra.</summary>
        public static string ApplyCase(string text, CaseMode mode)
        {
            switch (mode)
            {
                case CaseMode.Upper: return text.ToUpperInvariant();
                case CaseMode.Lower: return text.ToLowerInvariant();
                case CaseMode.Title:
                {
                    var chars = text.ToCharArray();
                    bool newWord = true;
                    for (int i = 0; i < chars.Length; i++)
                    {
                        if (char.IsLetter(chars[i]))
                        {
                            chars[i] = newWord ? char.ToUpperInvariant(chars[i]) : char.ToLowerInvariant(chars[i]);
                            newWord = false;
                        }
                        else newWord = true;
                    }
                    return new string(chars);
                }
                default: return text;
            }
        }

        /// <summary>Quita acentos y diéresis (á→a, é→e, ñ→n, ü→u).</summary>
        public static string RemoveDiacritics(string text)
        {
            string norm = text.Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder();
            foreach (char c in norm)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                    sb.Append(c);
            }
            return sb.ToString().Normalize(NormalizationForm.FormC);
        }

        /// <summary>Limpieza del nombre: espacios dobles, acentos, espacios a guiones, caracteres raros.</summary>
        public static string CleanName(string text, bool collapseSpaces, bool removeAccents, bool spacesToDashes, bool removeStrange)
        {
            string s = text;
            if (removeAccents) s = RemoveDiacritics(s);
            if (removeStrange)
            {
                var sb = new StringBuilder();
                foreach (char c in s)
                {
                    if (char.IsLetterOrDigit(c) || c == ' ' || c == '-' || c == '_' || c == '.' || c == '(' || c == ')' || c == '[' || c == ']')
                        sb.Append(c);
                }
                s = sb.ToString();
            }
            if (collapseSpaces) s = Regex.Replace(s, "\\s+", " ");
            if (spacesToDashes) s = s.Replace(' ', '-');
            return s;
        }

        /// <summary>Reemplaza todas las apariciones de find por replace (con o sin distincion de mayusculas).</summary>
        public static string ApplyFindReplace(string text, string find, string replace, bool matchCase)
        {
            if (string.IsNullOrEmpty(find)) return text;
            var cmp = matchCase ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
            var sb = new StringBuilder();
            int pos = 0;
            while (true)
            {
                int idx = text.IndexOf(find, pos, cmp);
                if (idx < 0) { sb.Append(text, pos, text.Length - pos); break; }
                sb.Append(text, pos, idx - pos);
                sb.Append(replace);
                pos = idx + find.Length;
            }
            return sb.ToString();
        }

        /// <summary>Formatos de fecha: 0 AAAA-MM-DD, 1 AAAAMMDD, 2 DD-MM-AAAA, 3 AAAA-MM-DD_HHmmss.</summary>
        public static string FormatDateValue(DateTime dt, int formatIndex) => formatIndex switch
        {
            1 => dt.ToString("yyyyMMdd"),
            2 => dt.ToString("dd-MM-yyyy"),
            3 => dt.ToString("yyyy-MM-dd_HHmmss"),
            _ => dt.ToString("yyyy-MM-dd"),
        };

        /// <summary>Deja solo letras y digitos para una extension nueva (sin el punto).</summary>
        public static string SanitizeExtension(string text)
        {
            var sb = new StringBuilder();
            foreach (char c in text.Trim().TrimStart('.'))
            {
                if (char.IsLetterOrDigit(c)) sb.Append(c);
            }
            return sb.ToString();
        }

        // ---- Pipeline completa del nombre (v1.1.0) ----
        // Orden: origen de la base -> buscar y reemplazar -> fecha del archivo
        // -> prefijo/sufijo -> incremento -> mayusculas y limpieza (sobre el
        // texto, no sobre el incremento) -> extension.

        public sealed class NameOptions
        {
            public int BaseSource;      // 0 texto, 1 original, 2 importado, 3 metadatos
            public string BaseText = "Archivo";
            public string Separator = "-";
            public IncrementKind Kind;
            public long StartNumber = 1;
            // Inicio numerico tal como lo escribio el usuario (v1.2.0): si viene,
            // manda sobre StartNumber y su longitud es el ancho minimo, asi
            // "000" da 000, 001, 002... y "007" da 007, 008, 009, 010...
            public string? StartText;
            public string StartAlpha = "A";
            public long Step = 1;
            public int Digits;
            public bool Lower;
            // Texto despues del consecutivo (v1.2.0): se une con el separador,
            // ej. Foto-1-Final. El Sufijo sigue pegado directo, ej. Foto-1 (copia).
            public string AfterText = "";
            public string Find = "";
            public string Replace = "";
            public bool MatchCase;
            public string Prefix = "";
            public string Suffix = "";
            public CaseMode Case;
            public bool CleanSpaces, CleanAccents, SpacesToDash, RemoveStrange;
            public int ExtMode;         // 0 conservar, 1 minusculas, 2 mayusculas, 3 cambiar, 4 quitar
            public string ExtText = "";
            public bool AddDate;
            public int DateKind;        // 0 creacion, 1 modificacion
            public int DateFormat;      // 0 AAAA-MM-DD, 1 AAAAMMDD, 2 DD-MM-AAAA, 3 AAAA-MM-DD_HHmmss
            public int DatePos;         // 0 antes del nombre, 1 despues del nombre
            public int MetaMode;        // 0 automatico, 1 solo fotos, 2 solo musica
        }

        public sealed class NameRequest
        {
            public int Index;
            public string SourcePath = "";
            public string OriginalName = "";
            public string OriginalExt = "";
            public DateTime CreationTime;
            public DateTime LastWriteTime;
            public string? ImportedName;
            public bool HasImportedName;
            public DateTime? ExifDate;
            public string? Id3Artist;
            public string? Id3Title;
            public NameOptions Options = new();
        }

        private static string BaseFromMetadata(NameRequest req, out string? error)
        {
            error = null;
            bool isImage = req.OriginalExt.Equals(".jpg", StringComparison.OrdinalIgnoreCase)
                || req.OriginalExt.Equals(".jpeg", StringComparison.OrdinalIgnoreCase)
                || req.OriginalExt.Equals(".tif", StringComparison.OrdinalIgnoreCase)
                || req.OriginalExt.Equals(".tiff", StringComparison.OrdinalIgnoreCase);
            bool isAudio = req.OriginalExt.Equals(".mp3", StringComparison.OrdinalIgnoreCase);
            int mode = req.Options.MetaMode;
            if (mode == 1 || (mode == 0 && isImage))
            {
                if (req.ExifDate == null) { error = "Sin fecha EXIF en este archivo."; return ""; }
                return FormatDateValue(req.ExifDate.Value, req.Options.DateFormat);
            }
            if (mode == 2 || (mode == 0 && isAudio))
            {
                if (string.IsNullOrWhiteSpace(req.Id3Artist) && string.IsNullOrWhiteSpace(req.Id3Title))
                { error = "Sin etiquetas de música en este archivo."; return ""; }
                string artist = (req.Id3Artist ?? "").Trim();
                string title = (req.Id3Title ?? "").Trim();
                string joined = string.IsNullOrEmpty(artist) ? title
                    : string.IsNullOrEmpty(title) ? artist : artist + " - " + title;
                return SanitizeBaseName(joined);
            }
            error = "Sin metadatos en este archivo.";
            return "";
        }

        /// <summary>Arma el nombre nuevo completo. Devuelve el nombre y null si va bien,
        /// o "" y el motivo si ese archivo debe omitirse.</summary>
        public static (string NewName, string? SkipReason) BuildName(NameRequest req)
        {
            var o = req.Options;
            // 1. Nombre base segun el origen elegido.
            string baseName;
            switch (o.BaseSource)
            {
                case 1:
                    baseName = req.OriginalName;
                    break;
                case 2:
                    if (!req.HasImportedName || req.ImportedName == null)
                        return ("", "Sin línea en el archivo importado.");
                    baseName = SanitizeBaseName(req.ImportedName);
                    break;
                case 3:
                    baseName = BaseFromMetadata(req, out string? metaError);
                    if (metaError != null) return ("", metaError);
                    break;
                default:
                    baseName = SanitizeBaseName(o.BaseText);
                    break;
            }
            // 2. Buscar y reemplazar sobre la base.
            baseName = ApplyFindReplace(baseName, o.Find, o.Replace, o.MatchCase);
            // 3. Fecha del archivo como segmento.
            string dateSeg = "";
            if (o.AddDate)
            {
                DateTime dt = o.DateKind == 1 ? req.LastWriteTime : req.CreationTime;
                dateSeg = FormatDateValue(dt, o.DateFormat);
            }
            // 4. Incremento. El inicio numerico puede venir como texto con
            // ceros (000, 007): el valor es el numero y el ancho minimo es
            // la longitud escrita, para que la cadena crezca 000, 001, 002...
            long start;
            int effectiveDigits = o.Digits;
            if (o.Kind == IncrementKind.Alphabet)
            {
                if (!TryParseAlphabet(o.StartAlpha, out start))
                    return ("", "El inicio del abecedario debe ser una o más letras (A…Z, AA…).");
            }
            else if (o.Kind == IncrementKind.Numeric && o.StartText != null)
            {
                string t = o.StartText.Trim();
                if (t.Length == 0 || !t.All(char.IsDigit))
                    return ("", "El inicio debe ser un número (puede llevar ceros, ej. 000 o 007).");
                if (!long.TryParse(t, out start))
                    return ("", "El número inicial es demasiado grande.");
                effectiveDigits = Math.Max(o.Digits, t.Length);
            }
            else start = o.StartNumber;
            string? startError = ValidateStart(o.Kind, start);
            if (startError != null) return ("", startError);
            long incValue = start + (long)req.Index * o.Step;
            string? rangeError = o.Kind switch
            {
                IncrementKind.Roman when incValue < RomanMin || incValue > RomanMax
                    => $"El valor {incValue} no tiene número romano (1–3999).",
                IncrementKind.Alphabet when incValue < 1
                    => "El valor no tiene letra.",
                IncrementKind.Numeric when incValue < 0
                    => "El valor es negativo.",
                _ => null,
            };
            if (rangeError != null) return ("", rangeError);
            string inc = FormatIncrement(o.Kind, incValue, effectiveDigits, o.Lower);
            // 5. Mayusculas y limpieza sobre el texto (no sobre el incremento ni la fecha).
            string TransformText(string t)
            {
                string s = ApplyCase(t, o.Case);
                return CleanName(s, o.CleanSpaces, o.CleanAccents, o.SpacesToDash, o.RemoveStrange);
            }
            string prefix = TransformText(o.Prefix);
            string suffix = TransformText(o.Suffix);
            string afterText = TransformText(o.AfterText).Trim();
            baseName = TransformText(baseName);
            // 6. Armado: prefijo + [fecha] + base + [fecha] + consecutivo
            // + [texto despues del consecutivo] + sufijo.
            var segments = new List<string>();
            if (o.AddDate && o.DatePos == 0 && dateSeg.Length > 0) segments.Add(dateSeg);
            if (baseName.Length > 0) segments.Add(baseName);
            if (o.AddDate && o.DatePos == 1 && dateSeg.Length > 0) segments.Add(dateSeg);
            segments.Add(inc);
            if (afterText.Length > 0) segments.Add(afterText);
            string stem = (prefix + string.Join(o.Separator, segments) + suffix).Trim();
            if (stem.Length == 0) return ("", "El nombre quedó vacío.");
            // 7. Extension.
            string ext;
            if (o.ExtMode == 1) ext = req.OriginalExt.ToLowerInvariant();
            else if (o.ExtMode == 2) ext = req.OriginalExt.ToUpperInvariant();
            else if (o.ExtMode == 3)
            {
                string e = SanitizeExtension(o.ExtText);
                ext = e.Length > 0 ? "." + e : req.OriginalExt;
            }
            else if (o.ExtMode == 4) ext = "";
            else ext = req.OriginalExt;
            return (stem + ext, null);
        }
    }
}
