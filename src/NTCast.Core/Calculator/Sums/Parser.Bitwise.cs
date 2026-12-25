namespace NTCast.Core.Calc;

public static partial class Calculator
{
    /// <summary>The bit operators, which bind more loosely than arithmetic: | then xor then &amp; then shifts.</summary>
    private sealed partial class Parser
    {
        private const double LargestExactInteger = 9007199254740992;
        private const int LargestShift = 63;

        private Value Expression()
        {
            var left = ExclusiveOr();
            while (Take('|')) left = Bits(left, ExclusiveOr(), (a, b) => a | b);
            return left;
        }

        private Value ExclusiveOr()
        {
            var left = And();
            while (TakeWord("xor") || Take('⊻')) left = Bits(left, And(), (a, b) => a ^ b);
            return left;
        }

        /// <summary>Keeps "5 xor 3" from reading as five times "or".</summary>
        private bool IsXorAhead()
        {
            var start = at;
            var found = TakeWord("xor");
            at = start;
            return found;
        }

        private Value And()
        {
            var left = Shift();
            while (Take('&')) left = Bits(left, Shift(), (a, b) => a & b);
            return left;
        }

        private Value Shift()
        {
            var left = Sum();
            while (true)
            {
                if (TakePair('<')) left = Bits(left, Sum(), ShiftLeft);
                else if (TakePair('>')) left = Bits(left, Sum(), (a, b) => a >> ShiftCount(b));
                else return left;
            }
        }

        /// <summary>Takes "&lt;&lt;" or "&gt;&gt;".</summary>
        private bool TakePair(char arrow)
        {
            Skip();
            if (at + 1 >= text.Length || text[at] != arrow || text[at + 1] != arrow) return false;
            at += 2;
            return true;
        }

        private Value Invert(Value value)
        {
            Operations++;
            return new Value(~Integer(value));
        }

        private Value Bits(Value left, Value right, Func<long, long, long> operate)
        {
            Operations++;
            var result = operate(Integer(left), Integer(right));
            return Math.Abs((double)result) <= LargestExactInteger ? new Value(result) : throw Fail();
        }

        private static long Integer(Value value)
        {
            var whole = value.Unit is null && !value.Percent && value.Number == Math.Truncate(value.Number);
            // Strictly below, because 2^53 + 1 is typed and arrives as 2^53.
            return whole && Math.Abs(value.Number) < LargestExactInteger ? (long)value.Number : throw Fail();
        }

        private static int ShiftCount(long count) => count is >= 0 and <= LargestShift ? (int)count : throw Fail();

        private static long ShiftLeft(long value, long count)
        {
            var places = ShiftCount(count);
            var result = value << places;
            return result >> places == value ? result : throw Fail();
        }
    }
}
