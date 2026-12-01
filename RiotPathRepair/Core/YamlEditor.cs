using System;
using System.Text;
using System.Text.RegularExpressions;

namespace RiotPathRepair.Core
{
    /// <summary>
    /// Lee y reescribe SOLO el valor de dos propiedades, sin parsear ni regenerar el YAML.
    /// Todo lo demás (comentarios, orden, saltos de línea, BOM, indentación) se conserva byte a byte.
    /// </summary>
    public static class YamlEditor
    {
        public const string FullPathKey = "product_install_full_path";
        public const string RootKey = "product_install_root";

        private class Parsed
        {
            public char Quote;     // '\0' si el valor no lleva comillas
            public string Value;   // valor lógico (sin comillas ni escapes)
            public string Suffix;  // lo que sigue al valor en la línea (espacios, comentario)
        }

        /// <summary>Devuelve el valor lógico de la propiedad. Falla si falta o está duplicada.</summary>
        public static string ReadProperty(byte[] data, string key)
        {
            string text = Decode(data);
            Parsed parsed;
            FindProperty(text, key, out parsed);
            return parsed.Value;
        }

        /// <summary>Devuelve el contenido del archivo con las dos propiedades actualizadas.</summary>
        public static byte[] Update(byte[] data, string fullPath, string root)
        {
            bool bom = HasBom(data);
            string text = Decode(data);
            text = Replace(text, FullPathKey, fullPath);
            text = Replace(text, RootKey, root);
            return Encode(text, bom);
        }

        // ---------- búsqueda y sustitución ----------

        private static Group FindProperty(string text, string key, out Parsed parsed)
        {
            MatchCollection matches = Regex.Matches(
                text,
                "^[ \\t]*" + Regex.Escape(key) + "[ \\t]*:[ \\t]*(?<val>[^\\r\\n]*)",
                RegexOptions.Multiline);

            if (matches.Count == 0)
                throw new RepairException("No se encontró la propiedad '" + key + "'.");
            if (matches.Count > 1)
                throw new RepairException("La propiedad '" + key + "' aparece duplicada (" + matches.Count + " veces).");

            Group val = matches[0].Groups["val"];
            parsed = Parse(val.Value, key);
            return val;
        }

        private static string Replace(string text, string key, string newValue)
        {
            Parsed parsed;
            Group g = FindProperty(text, key, out parsed);
            string raw = Format(newValue, parsed);
            return text.Substring(0, g.Index) + raw + parsed.Suffix + text.Substring(g.Index + g.Length);
        }

        private static Parsed Parse(string raw, string key)
        {
            Parsed p = new Parsed();

            if (raw.Length > 0 && (raw[0] == '"' || raw[0] == '\''))
            {
                p.Quote = raw[0];
                int end = FindClosingQuote(raw);
                if (end < 0)
                    throw new RepairException("El valor de '" + key + "' tiene comillas sin cerrar.");

                string inner = raw.Substring(1, end - 1);
                p.Suffix = raw.Substring(end + 1);
                p.Value = p.Quote == '"' ? inner.Replace("\\\\", "\\") : inner.Replace("''", "'");
            }
            else
            {
                p.Quote = '\0';
                string body;
                if (raw.StartsWith("#"))
                {
                    body = "";
                    p.Suffix = " " + raw;
                }
                else
                {
                    Match comment = Regex.Match(raw, "\\s#");
                    body = (comment.Success ? raw.Substring(0, comment.Index) : raw).TrimEnd();
                    p.Suffix = raw.Substring(body.Length);
                }
                p.Value = body;
            }
            return p;
        }

        private static int FindClosingQuote(string raw)
        {
            char q = raw[0];
            for (int i = 1; i < raw.Length; i++)
            {
                char c = raw[i];
                if (q == '"' && c == '\\') { i++; continue; }
                if (c == q)
                {
                    if (q == '\'' && i + 1 < raw.Length && raw[i + 1] == '\'') { i++; continue; }
                    return i;
                }
            }
            return -1;
        }

        /// <summary>Escribe el valor nuevo imitando el formato del valor existente.</summary>
        private static string Format(string newValue, Parsed old)
        {
            string v = PathAnalyzer.TrimSeparators(newValue);

            bool forward = old.Value.IndexOf('/') >= 0 && old.Value.IndexOf('\\') < 0;
            bool trailing = old.Value.EndsWith("\\", StringComparison.Ordinal)
                         || old.Value.EndsWith("/", StringComparison.Ordinal);
            char sep = forward ? '/' : '\\';

            if (forward) v = v.Replace('\\', '/');
            if (trailing && v.Length > 0 && v[v.Length - 1] != sep) v += sep;

            char quote = old.Quote;
            if (quote == '\0' && (v.Contains(" #") || v.Contains(": "))) quote = '"';

            if (quote == '"') return "\"" + v.Replace("\\", "\\\\") + "\"";
            if (quote == '\'') return "'" + v.Replace("'", "''") + "'";
            return v;
        }

        // ---------- codificación (UTF-8 estricto, conserva el BOM) ----------

        private static bool HasBom(byte[] d)
        {
            return d.Length >= 3 && d[0] == 0xEF && d[1] == 0xBB && d[2] == 0xBF;
        }

        private static string Decode(byte[] d)
        {
            if (d.Length >= 2 && ((d[0] == 0xFF && d[1] == 0xFE) || (d[0] == 0xFE && d[1] == 0xFF)))
                throw new RepairException("El archivo no usa codificación UTF-8; no se puede editar de forma segura.");

            try
            {
                int skip = HasBom(d) ? 3 : 0;
                return new UTF8Encoding(false, true).GetString(d, skip, d.Length - skip);
            }
            catch (DecoderFallbackException)
            {
                throw new RepairException("El archivo contiene caracteres no válidos en UTF-8; no se puede editar de forma segura.");
            }
        }

        private static byte[] Encode(string text, bool bom)
        {
            byte[] body = new UTF8Encoding(false).GetBytes(text);
            if (!bom) return body;

            byte[] result = new byte[body.Length + 3];
            result[0] = 0xEF; result[1] = 0xBB; result[2] = 0xBF;
            Buffer.BlockCopy(body, 0, result, 3, body.Length);
            return result;
        }
    }
}
