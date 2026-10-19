using System;

namespace TeachingAndLearning.EquationsOfMotion
{
    /// <summary>Keypad buffer: digits, one decimal point, sign toggle, backspace, clear. Text only; parsing happens on submit.</summary>
    [Serializable]
    public sealed class EomNumericEntry
    {
        public const int MaxLength = 9;
        public string buffer = string.Empty;

        public string Text { get { return buffer; } }
        public string Display { get { return buffer.StartsWith("-") ? "\u2212" + buffer.Substring(1) : buffer; } }

        int DigitCount { get { int n = 0; foreach (char c in buffer) if (c >= '0' && c <= '9') n++; return n; } }

        public bool Digit(int d)
        {
            if (d < 0 || d > 9 || buffer.Length >= MaxLength) return false;
            string body = buffer.StartsWith("-") ? buffer.Substring(1) : buffer;
            if (body == "0") { buffer = (buffer.StartsWith("-") ? "-" : string.Empty) + d; return true; }
            buffer += (char)('0' + d);
            return true;
        }

        public bool Decimal()
        {
            if (buffer.Contains(".") || buffer.Length >= MaxLength) return false;
            if (DigitCount == 0) buffer += "0";
            buffer += ".";
            return true;
        }

        public void ToggleSign() { buffer = buffer.StartsWith("-") ? buffer.Substring(1) : "-" + buffer; }

        public void Backspace() { if (buffer.Length > 0) buffer = buffer.Substring(0, buffer.Length - 1); }

        public void Clear() { buffer = string.Empty; }

        public void Set(string s) { buffer = s ?? string.Empty; }
    }
}