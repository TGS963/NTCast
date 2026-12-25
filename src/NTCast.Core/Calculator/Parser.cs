using System.Globalization;

namespace NTCast.Core.Calc;

public static partial class Calculator
{
    /// <summary>Recursive descent over the text itself. Throws <see cref="CalcException"/> for anything that is not a sum.</summary>
    private sealed partial class Parser(string text)
    {
        private const int MaximumDepth = 64;
        private int at, depth, argumentLists;

        /// <summary>Zero for a bare number, which deserves no answer.</summary>
        public int Operations { get; private set; }

        public Value Run()
        {
            var value = Expression();
            Skip();
            if (at != text.Length || !double.IsFinite(value.Number)) throw Fail();
            return value;
        }

        private static CalcException Fail() => new("not a calculation");
        private void Skip() { while (at < text.Length && text[at] == ' ') at++; }
        private char Peek() { Skip(); return at < text.Length ? text[at] : '\0'; }

        private bool Take(char c)
        {
            if (Peek() != c) return false;
            at++;
            return true;
        }

        private bool TakeWord(string word)
        {
            Skip();
            if (string.Compare(text, at, word, 0, word.Length, StringComparison.OrdinalIgnoreCase) != 0) return false;
            var end = at + word.Length;
            if (end < text.Length && char.IsLetterOrDigit(text[end])) return false;
            at = end;
            return true;
        }

        private Value Sum()
        {
            if (++depth > MaximumDepth) throw Fail();
            var left = Product();
            while (true)
            {
                var sign = Take('+') ? 1 : Take('-') ? -1 : 0;
                if (sign == 0) break;
                var right = Product();
                Operations++;
                // 450 + 20% grows by a fifth; it does not add 0.2.
                left = right.Percent && !left.Percent ? left with { Number = left.Number * (1 + sign * right.Number) } : Add(left, right, sign);
            }
            depth--;
            return left;
        }

        private static Value Add(Value left, Value right, int sign)
        {
            if (left.Unit is null != right.Unit is null) throw Fail();
            if (right.Unit is null) return new Value(left.Number + sign * right.Number, null, left.Percent && right.Percent);
            if (right.Unit.Category == "temperature") throw Fail();
            // The last unit wins: 10kg + 500g is 10,500 g.
            return new Value(Convert(left, right.Unit).Number + sign * right.Number, right.Unit);
        }

        private Value Product()
        {
            var left = Unary();
            while (true)
            {
                if (Take('*')) left = Multiply(left, Unary());
                else if (Take('/')) left = Divide(left, Unary());
                else if (TakeWord("mod") || TakeSpacedPercent()) left = Remainder(left, Unary());
                else if (TakeTimesLetter()) left = Multiply(left, Unary());
                else if (StartsFactor(left)) left = Multiply(left, Power());
                else return left;
                Operations++;
            }
        }

        private static Value Multiply(Value left, Value right)
        {
            if (Rates.Distance(left, right) is { } distance) return distance;
            if (left.Unit is not null && right.Unit is not null) throw Fail();
            return new Value(left.Number * right.Number, left.Unit ?? right.Unit);
        }

        private static Value Divide(Value left, Value right)
        {
            if (Rates.Quotient(left, right) is { } quotient) return quotient;
            if (right.Unit is not null)
            {
                if (left.Unit is null) throw Fail();
                return new Value(left.Number / Convert(right, left.Unit).Number);
            }
            return new Value(left.Number / right.Number, left.Unit);
        }

        private static Value Remainder(Value left, Value right) =>
            left.Unit is null && right.Unit is null && right.Number != 0 ? new Value(left.Number % right.Number) : throw Fail();

        /// <summary>"10 % 3" is a remainder; "10%" and "10 %" are percentages.</summary>
        private bool TakeSpacedPercent()
        {
            var start = at;
            while (start < text.Length && text[start] == ' ') start++;
            if (start == 0 || start + 2 >= text.Length || text[start] != '%' || text[start - 1] != ' ' || text[start + 1] != ' ') return false;
            var next = text[start + 2];
            if (!char.IsLetterOrDigit(next) && next is not ('(' or '.' or '-')) return false;
            at = start + 1;
            return true;
        }

        /// <summary>The x in 3x3, 3 x 3 and 2xpi.</summary>
        private bool TakeTimesLetter()
        {
            if (Peek() is not ('x' or 'X') || at + 1 >= text.Length || IsXorAhead()) return false;
            at++;
            return true;
        }

        /// <summary>Whether a factor follows with no operator, as in 2(3+1), 2pi or 5 ft 3 in.</summary>
        private bool StartsFactor(Value left)
        {
            var next = Peek();
            if (next == '(') return true;
            return !left.Percent && (next == 'π' || (char.IsLetter(next) && (Constant(peek: true) is not null || IsFunctionAhead())));
        }

        /// <summary>min is a unit in "90 min" and a function in "2 min(3, 4)".</summary>
        private bool IsCallAhead()
        {
            Skip();
            var end = at;
            while (end < text.Length && char.IsLetterOrDigit(text[end])) end++;
            return end < text.Length && text[end] == '(' && Functions.IsFunction(text[at..end]);
        }

        private bool IsFunctionAhead()
        {
            var end = at;
            while (end < text.Length && char.IsLetterOrDigit(text[end])) end++;
            return Functions.IsFunction(text[at..end]);
        }

        private Value Unary()
        {
            if (++depth > MaximumDepth) throw Fail();
            try
            {
                if (Take('-'))
                {
                    var value = Unary();
                    return value with { Number = -value.Number };
                }
                if (Take('~')) return Invert(Unary());
                return Take('+') ? Unary() : Power();
            }
            finally { depth--; }
        }

        private Value Power()
        {
            var left = Postfix();
            if (!Take('^')) return left;
            var right = Unary();
            if (left.Unit is not null || right.Unit is not null) throw Fail();
            Operations++;
            return new Value(Math.Pow(left.Number, right.Number));
        }

        private Value Postfix()
        {
            var value = Primary();
            while (true)
            {
                if (Peek() == '!')
                {
                    at++;
                    value = value.Unit is null ? new Value(Functions.Factorial(value.Number) ?? throw Fail()) : throw Fail();
                    Operations++;
                }
                else if (Peek() == '%' && !IsSpacedPercent())
                {
                    at++;
                    if (value.Unit is not null || value.Percent) throw Fail();
                    value = new Value(value.Number / 100, null, Percent: true);
                    Operations++;
                }
                else if (value.Unit is null && !value.Percent && !IsCallAhead() && UnitAhead() is { } unit)
                {
                    value = new Value(value.Number, unit);
                    // 5 ft 3 in is one length.
                    while (char.IsAsciiDigit(Peek()))
                    {
                        var part = Primary();
                        if (UnitAhead() is not { } smaller || smaller.Category != unit.Category || smaller.Factor >= unit.Factor) throw Fail();
                        value = new Value(Convert(value, smaller).Number + part.Number, unit = smaller);
                        Operations++;
                    }
                }
                else return value;
            }
        }

        private bool IsSpacedPercent()
        {
            var saved = at;
            var spaced = TakeSpacedPercent();
            at = saved;
            return spaced;
        }

        private Unit? UnitAhead()
        {
            var next = Peek();
            if (!char.IsLetter(next) && next is not ('°' or 'º')) return null;
            // 3x3 multiplies, and "2 mod 3" is not two of anything.
            if (Units.At(text, at) is not { } found) return null;
            at += found.Length;
            return found.Unit;
        }

        private Value Primary()
        {
            var next = Peek();
            if (next == '(')
            {
                at++;
                var outer = argumentLists;
                argumentLists = 0;
                var value = Expression();
                argumentLists = outer;
                if (!Take(')')) throw Fail();
                return value;
            }
            if (char.IsAsciiDigit(next) || next == '.') return Number();
            if (Constant(peek: false) is { } constant) return new Value(constant);
            if (char.IsLetter(next)) return Call();
            throw Fail();
        }

        private double? Constant(bool peek)
        {
            var saved = at;
            double? value = Take('π') ? Math.PI : TakeWord("pi") ? Math.PI : TakeWord("tau") ? Math.Tau
                : TakeWord("phi") ? (1 + Math.Sqrt(5)) / 2 : TakeWord("e") ? Math.E : null;
            if (peek) at = saved;
            return value;
        }

        private Value Call()
        {
            Skip();
            var start = at;
            while (at < text.Length && char.IsLetterOrDigit(text[at])) at++;
            var name = text[start..at].ToLowerInvariant();
            if (!Functions.IsFunction(name)) throw Fail();
            var arguments = new List<Value>();
            if (Take('('))
            {
                argumentLists++;
                do arguments.Add(Expression()); while (Take(','));
                argumentLists--;
                if (!Take(')')) throw Fail();
            }
            else arguments.Add(Unary());
            Operations++;
            return Functions.Apply(name, arguments) ?? throw Fail();
        }

        private Value Number()
        {
            var start = at;
            if (text[at] == '0' && at + 1 < text.Length && char.ToLowerInvariant(text[at + 1]) is 'x' or 'b' or 'o' && BasedNumber() is { } based) return based;
            at = start;
            while (at < text.Length && (char.IsAsciiDigit(text[at]) || text[at] == '.' || IsGrouping())) at++;
            var digits = text[start..at].Replace(",", "");
            // Scientific notation only when the exponent hugs the mantissa.
            if (at < text.Length && text[at] is 'e' or 'E')
            {
                var exponent = at + 1;
                if (exponent < text.Length && text[exponent] is '+' or '-') exponent++;
                if (exponent < text.Length && char.IsAsciiDigit(text[exponent]))
                {
                    while (exponent < text.Length && char.IsAsciiDigit(text[exponent])) exponent++;
                    digits += text[at..exponent];
                    at = exponent;
                }
            }
            if (!double.TryParse(digits, NumberStyles.Float, CultureInfo.InvariantCulture, out var number)) throw Fail();
            if (at < text.Length && text[at] is 'k' or 'K' && (at + 1 == text.Length || !char.IsLetterOrDigit(text[at + 1]) && text[at + 1] != '/'))
            {
                at++;
                number *= 1000;
                Operations++;
            }
            else
            {
                var scale = TakeWord("thousand") ? 1e3 : TakeWord("million") ? 1e6 : TakeWord("billion") ? 1e9 : TakeWord("trillion") ? 1e12 : 1;
                if (scale > 1) { number *= scale; Operations++; }
            }
            if (!double.IsFinite(number)) throw Fail();
            return new Value(number);
        }

        /// <summary>A comma groups digits only outside a function's arguments: 1,000 but hypot(3,4).</summary>
        private bool IsGrouping()
        {
            if (text[at] != ',' || argumentLists > 0 || at + 3 >= text.Length) return false;
            for (var i = 1; i <= 3; i++) if (!char.IsAsciiDigit(text[at + i])) return false;
            return at + 4 >= text.Length || !char.IsAsciiDigit(text[at + 4]);
        }

        private Value? BasedNumber()
        {
            var radix = char.ToLowerInvariant(text[at + 1]) switch { 'x' => 16, 'b' => 2, _ => 8 };
            var start = at += 2;
            while (at < text.Length && char.IsAsciiHexDigit(text[at])) at++;
            try
            {
                if (at == start) return null;
                var value = System.Convert.ToInt64(text[start..at], radix);
                Operations++;
                return value is >= 0 and <= 9007199254740992 ? new Value(value) : null;
            }
            catch (Exception e) when (e is FormatException or OverflowException or ArgumentException) { return null; }
        }
    }
}
