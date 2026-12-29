// Screw Club - tiny JSON reader/writer used by the level files.
// Plain C# so the game and the level checker read level files in exactly the same way.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace ScrewClub.Core
{
    public static class Json
    {
        // ------------------------------------------------------------------ reading

        /// <summary>
        /// Parses JSON text into Dictionary&lt;string, object&gt;, List&lt;object&gt;,
        /// double, string, bool or null. Throws FormatException on bad input.
        /// </summary>
        public static object Parse(string text)
        {
            if (text == null) throw new FormatException("JSON text is null");
            int i = 0;
            SkipWs(text, ref i);
            object v = ParseValue(text, ref i);
            SkipWs(text, ref i);
            if (i != text.Length) throw Error(text, i, "unexpected text after the end");
            return v;
        }

        private static FormatException Error(string t, int i, string msg)
        {
            int line = 1;
            for (int k = 0; k < i && k < t.Length; k++) if (t[k] == '\n') line++;
            return new FormatException("JSON error on line " + line + ": " + msg);
        }

        private static void SkipWs(string t, ref int i)
        {
            while (i < t.Length)
            {
                char c = t[i];
                if (c == ' ' || c == '\t' || c == '\n' || c == '\r' || c == '﻿') { i++; continue; }
                break;
            }
        }

        private static object ParseValue(string t, ref int i)
        {
            if (i >= t.Length) throw Error(t, i, "unexpected end");
            char c = t[i];
            if (c == '{') return ParseObject(t, ref i);
            if (c == '[') return ParseArray(t, ref i);
            if (c == '"') return ParseString(t, ref i);
            if (c == 't') { Expect(t, ref i, "true"); return true; }
            if (c == 'f') { Expect(t, ref i, "false"); return false; }
            if (c == 'n') { Expect(t, ref i, "null"); return null; }
            if (c == '-' || (c >= '0' && c <= '9')) return ParseNumber(t, ref i);
            throw Error(t, i, "unexpected character '" + c + "'");
        }

        private static void Expect(string t, ref int i, string word)
        {
            if (string.CompareOrdinal(t, i, word, 0, word.Length) != 0) throw Error(t, i, "expected " + word);
            i += word.Length;
        }

        private static Dictionary<string, object> ParseObject(string t, ref int i)
        {
            var d = new Dictionary<string, object>();
            i++; // {
            SkipWs(t, ref i);
            if (i < t.Length && t[i] == '}') { i++; return d; }
            while (true)
            {
                SkipWs(t, ref i);
                if (i >= t.Length || t[i] != '"') throw Error(t, i, "expected a name in quotes");
                string key = ParseString(t, ref i);
                SkipWs(t, ref i);
                if (i >= t.Length || t[i] != ':') throw Error(t, i, "expected ':'");
                i++;
                SkipWs(t, ref i);
                d[key] = ParseValue(t, ref i);
                SkipWs(t, ref i);
                if (i < t.Length && t[i] == ',') { i++; continue; }
                if (i < t.Length && t[i] == '}') { i++; return d; }
                throw Error(t, i, "expected ',' or '}'");
            }
        }

        private static List<object> ParseArray(string t, ref int i)
        {
            var l = new List<object>();
            i++; // [
            SkipWs(t, ref i);
            if (i < t.Length && t[i] == ']') { i++; return l; }
            while (true)
            {
                SkipWs(t, ref i);
                l.Add(ParseValue(t, ref i));
                SkipWs(t, ref i);
                if (i < t.Length && t[i] == ',') { i++; continue; }
                if (i < t.Length && t[i] == ']') { i++; return l; }
                throw Error(t, i, "expected ',' or ']'");
            }
        }

        private static string ParseString(string t, ref int i)
        {
            var sb = new StringBuilder();
            i++; // opening quote
            while (i < t.Length)
            {
                char c = t[i++];
                if (c == '"') return sb.ToString();
                if (c != '\\') { sb.Append(c); continue; }
                if (i >= t.Length) break;
                char e = t[i++];
                switch (e)
                {
                    case '"': sb.Append('"'); break;
                    case '\\': sb.Append('\\'); break;
                    case '/': sb.Append('/'); break;
                    case 'b': sb.Append('\b'); break;
                    case 'f': sb.Append('\f'); break;
                    case 'n': sb.Append('\n'); break;
                    case 'r': sb.Append('\r'); break;
                    case 't': sb.Append('\t'); break;
                    case 'u':
                        if (i + 4 > t.Length) throw Error(t, i, "bad \\u escape");
                        sb.Append((char)int.Parse(t.Substring(i, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture));
                        i += 4;
                        break;
                    default: throw Error(t, i, "bad escape");
                }
            }
            throw Error(t, i, "unterminated string");
        }

        private static object ParseNumber(string t, ref int i)
        {
            int start = i;
            if (t[i] == '-') i++;
            while (i < t.Length)
            {
                char c = t[i];
                if ((c >= '0' && c <= '9') || c == '.' || c == 'e' || c == 'E' || c == '+' || c == '-') i++;
                else break;
            }
            double v;
            if (!double.TryParse(t.Substring(start, i - start), NumberStyles.Float, CultureInfo.InvariantCulture, out v))
                throw Error(t, start, "bad number");
            return v;
        }

        // ------------------------------------------------------------------ typed helpers

        public static Dictionary<string, object> AsObject(object o, string what)
        {
            var d = o as Dictionary<string, object>;
            if (d == null) throw new FormatException(what + " must be an object { }");
            return d;
        }

        public static List<object> AsArray(object o, string what)
        {
            var l = o as List<object>;
            if (l == null) throw new FormatException(what + " must be a list [ ]");
            return l;
        }

        public static object Get(Dictionary<string, object> d, string key)
        {
            object v;
            return d.TryGetValue(key, out v) ? v : null;
        }

        public static double GetNumber(Dictionary<string, object> d, string key, double fallback)
        {
            object v = Get(d, key);
            if (v is double) return (double)v;
            return fallback;
        }

        public static int GetInt(Dictionary<string, object> d, string key, int fallback)
        {
            object v = Get(d, key);
            if (v is double) return (int)Math.Round((double)v);
            return fallback;
        }

        public static string GetString(Dictionary<string, object> d, string key, string fallback)
        {
            string s = Get(d, key) as string;
            return s ?? fallback;
        }

        public static bool GetBool(Dictionary<string, object> d, string key, bool fallback)
        {
            object v = Get(d, key);
            if (v is bool) return (bool)v;
            return fallback;
        }

        public static double ToNumber(object o, string what)
        {
            if (o is double) return (double)o;
            throw new FormatException(what + " must be a number");
        }

        // ------------------------------------------------------------------ writing

        /// <summary>
        /// Writes JSON. Short lists of numbers (like [3, 4]) stay on one line so level
        /// files remain easy for people to read and edit.
        /// </summary>
        public static string Write(object value)
        {
            var sb = new StringBuilder();
            WriteValue(sb, value, 0);
            sb.Append('\n');
            return sb.ToString();
        }

        private static bool IsSimple(object v)
        {
            return v == null || v is double || v is int || v is long || v is float || v is bool || v is string;
        }

        private static bool IsInline(object v)
        {
            if (IsSimple(v)) return true;
            var l = v as System.Collections.IList;
            if (l == null) return false;
            if (l.Count > 12) return false;
            foreach (object e in l)
            {
                if (IsSimple(e)) continue;
                var inner = e as System.Collections.IList;
                if (inner == null || inner.Count > 4) return false;
                foreach (object x in inner) if (!IsSimple(x)) return false;
            }
            return true;
        }

        private static void Indent(StringBuilder sb, int n) { sb.Append(' ', n * 2); }

        private static void WriteValue(StringBuilder sb, object v, int depth)
        {
            if (v == null) { sb.Append("null"); return; }
            if (v is string) { WriteString(sb, (string)v); return; }
            if (v is bool) { sb.Append((bool)v ? "true" : "false"); return; }
            if (v is double) { sb.Append(FormatNumber((double)v)); return; }
            if (v is float) { sb.Append(FormatNumber((float)v)); return; }
            if (v is int) { sb.Append(((int)v).ToString(CultureInfo.InvariantCulture)); return; }
            if (v is long) { sb.Append(((long)v).ToString(CultureInfo.InvariantCulture)); return; }

            var dict = v as Dictionary<string, object>;
            if (dict != null)
            {
                if (dict.Count == 0) { sb.Append("{}"); return; }
                sb.Append("{\n");
                int n = 0;
                foreach (var kv in dict)
                {
                    Indent(sb, depth + 1);
                    WriteString(sb, kv.Key);
                    sb.Append(": ");
                    WriteValue(sb, kv.Value, depth + 1);
                    if (++n < dict.Count) sb.Append(',');
                    sb.Append('\n');
                }
                Indent(sb, depth);
                sb.Append('}');
                return;
            }

            var list = v as System.Collections.IList;
            if (list != null)
            {
                if (list.Count == 0) { sb.Append("[]"); return; }
                if (IsInline(list))
                {
                    sb.Append('[');
                    for (int i = 0; i < list.Count; i++)
                    {
                        if (i > 0) sb.Append(", ");
                        WriteValue(sb, list[i], depth);
                    }
                    sb.Append(']');
                    return;
                }
                sb.Append("[\n");
                for (int i = 0; i < list.Count; i++)
                {
                    Indent(sb, depth + 1);
                    WriteValue(sb, list[i], depth + 1);
                    if (i < list.Count - 1) sb.Append(',');
                    sb.Append('\n');
                }
                Indent(sb, depth);
                sb.Append(']');
                return;
            }
            throw new ArgumentException("Cannot write " + v.GetType().Name + " as JSON");
        }

        public static string FormatNumber(double d)
        {
            if (d == Math.Floor(d) && Math.Abs(d) < 1e15) return ((long)d).ToString(CultureInfo.InvariantCulture);
            return d.ToString("0.###", CultureInfo.InvariantCulture);
        }

        private static void WriteString(StringBuilder sb, string s)
        {
            sb.Append('"');
            foreach (char c in s)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 32) sb.Append("\\u").Append(((int)c).ToString("x4"));
                        else sb.Append(c);
                        break;
                }
            }
            sb.Append('"');
        }
    }
}
