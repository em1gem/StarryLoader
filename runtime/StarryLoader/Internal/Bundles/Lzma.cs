namespace StarryLoader.Internal.Bundles;

/// <summary>Unpacks LZMA data that starts with the usual five bytes of settings. .NET has no reader for it.</summary>
internal sealed class Lzma
{
    private const int LiteralStates = 7;

    private readonly byte[] _input;
    private int _position;
    private uint _range = uint.MaxValue;
    private uint _code;

    private Lzma(byte[] input, int position)
    {
        _input = input;
        _position = position;
    }

    public static byte[] Decompress(byte[] input, int offset, int size)
    {
        int settings = input[offset];
        // Five bytes of settings, then one that is always zero.
        var decoder = new Lzma(input, offset + 6);
        for (var i = 0; i < 4; i++)
        {
            decoder._code = decoder._code << 8 | decoder.NextByte();
        }

        return decoder.Run(settings % 9, settings / 9 % 5, settings / 45, size);
    }

    private byte[] Run(int literalContextBits, int literalPositionBits, int positionBits, int size)
    {
        var output = new byte[size];
        var literals = Probabilities(0x300 << literalContextBits + literalPositionBits);
        var isMatch = Probabilities(12 << 4);
        var isRepeat = Probabilities(12);
        var isOlderRepeat = Probabilities(12);
        var isThirdOrFourth = Probabilities(12);
        var isFourth = Probabilities(12);
        var isLongRepeat = Probabilities(12 << 4);
        var distanceSlots = Probabilities(4 << 6);
        var distances = Probabilities(128);
        var distanceEnds = Probabilities(16);
        var matchLengths = Probabilities(LengthProbabilities);
        var repeatLengths = Probabilities(LengthProbabilities);

        int state = 0, last = 0, second = 0, third = 0, fourth = 0;
        for (var at = 0; at < size;)
        {
            var position = at & (1 << positionBits) - 1;
            if (Bit(isMatch, state << 4 | position) == 0)
            {
                var previous = at > 0 ? output[at - 1] : 0;
                var context = ((at & (1 << literalPositionBits) - 1) << literalContextBits) + (previous >> 8 - literalContextBits);
                output[at] = Literal(literals, 0x300 * context, state >= LiteralStates ? output[at - last - 1] : -1);
                at++;
                state = state < 4 ? 0 : state < 10 ? state - 3 : state - 6;
                continue;
            }

            int length;
            if (Bit(isRepeat, state) == 0)
            {
                (second, third, fourth) = (last, second, third);
                length = Length(matchLengths, position);
                last = Distance(distanceSlots, distances, distanceEnds, length);
                state = state < LiteralStates ? 7 : 10;
                if (last == -1)
                {
                    throw new InvalidDataException("The data ends too early.");
                }
            }
            else
            {
                if (Bit(isOlderRepeat, state) == 0)
                {
                    if (Bit(isLongRepeat, state << 4 | position) == 0)
                    {
                        output[at] = output[at - last - 1];
                        at++;
                        state = state < LiteralStates ? 9 : 11;
                        continue;
                    }
                }
                else if (Bit(isThirdOrFourth, state) == 0)
                {
                    (last, second) = (second, last);
                }
                else if (Bit(isFourth, state) == 0)
                {
                    (last, second, third) = (third, last, second);
                }
                else
                {
                    (last, second, third, fourth) = (fourth, last, second, third);
                }

                length = Length(repeatLengths, position);
                state = state < LiteralStates ? 8 : 11;
            }

            for (var end = Math.Min(size, at + length + 2); at < end; at++)
            {
                output[at] = output[at - last - 1];
            }
        }

        return output;
    }

    // "matched" is the byte at the last distance if the previous step was a match, otherwise -1.
    private byte Literal(ushort[] probabilities, int offset, int matched)
    {
        var symbol = 1;
        while (matched >= 0 && symbol < 0x100)
        {
            var expected = matched >> 7 & 1;
            matched = matched << 1 & 0xff;
            var bit = Bit(probabilities, offset + (1 + expected << 8) + symbol);
            symbol = symbol << 1 | bit;
            if (bit != expected)
            {
                break;
            }
        }

        while (symbol < 0x100)
        {
            symbol = symbol << 1 | Bit(probabilities, offset + symbol);
        }

        return (byte)symbol;
    }

    private const int LengthProbabilities = 2 + (16 << 3) + (16 << 3) + 256;

    private int Length(ushort[] probabilities, int position)
    {
        if (Bit(probabilities, 0) == 0)
        {
            return Tree(probabilities, 2 + (position << 3), 3);
        }

        return Bit(probabilities, 1) == 0
            ? 8 + Tree(probabilities, 2 + (16 + position << 3), 3)
            : 16 + Tree(probabilities, 2 + (32 << 3), 8);
    }

    private int Distance(ushort[] slots, ushort[] distances, ushort[] ends, int length)
    {
        var slot = Tree(slots, Math.Min(length, 3) << 6, 6);
        if (slot < 4)
        {
            return slot;
        }

        var bits = (slot >> 1) - 1;
        var distance = (2 | slot & 1) << bits;
        return slot < 14
            ? distance + ReverseTree(distances, distance - slot, bits)
            : distance + (EqualBits(bits - 4) << 4) + ReverseTree(ends, 0, 4);
    }

    private static ushort[] Probabilities(int count)
    {
        var probabilities = new ushort[count];
        Array.Fill(probabilities, (ushort)1024);
        return probabilities;
    }

    private int Tree(ushort[] probabilities, int offset, int bits)
    {
        var symbol = 1;
        for (var i = 0; i < bits; i++)
        {
            symbol = symbol << 1 | Bit(probabilities, offset + symbol);
        }

        return symbol - (1 << bits);
    }

    private int ReverseTree(ushort[] probabilities, int offset, int bits)
    {
        int symbol = 1, result = 0;
        for (var i = 0; i < bits; i++)
        {
            var bit = Bit(probabilities, offset + symbol);
            symbol = symbol << 1 | bit;
            result |= bit << i;
        }

        return result;
    }

    private int EqualBits(int count)
    {
        var result = 0;
        for (var i = 0; i < count; i++)
        {
            _range >>= 1;
            var bit = _code >= _range ? 1 : 0;
            _code -= bit == 1 ? _range : 0;
            result = result << 1 | bit;
            Refill();
        }

        return result;
    }

    private int Bit(ushort[] probabilities, int index)
    {
        ref var probability = ref probabilities[index];
        var bound = (_range >> 11) * probability;
        int bit;
        if (_code < bound)
        {
            _range = bound;
            probability += (ushort)(2048 - probability >> 5);
            bit = 0;
        }
        else
        {
            _range -= bound;
            _code -= bound;
            probability -= (ushort)(probability >> 5);
            bit = 1;
        }

        Refill();
        return bit;
    }

    private void Refill()
    {
        if (_range < 1 << 24)
        {
            _range <<= 8;
            _code = _code << 8 | NextByte();
        }
    }

    private byte NextByte() => _input[_position++];
}
