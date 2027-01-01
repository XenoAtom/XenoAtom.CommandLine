// Copyright (c) Alexandre Mutel. All rights reserved.
// Licensed under the BSD-Clause 2 license.
// See license.txt file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace XenoAtom.CommandLine;

/// <summary>
/// A wrapper around an enum that provides parsing.
/// </summary>
/// <remarks>
/// A value is the name of an enum item, without regard to case, or its number. An enum with the <see cref="FlagsAttribute"/>
/// also accepts several names, separated by commas, and the number of such a combination.
/// </remarks>
/// <typeparam name="TEnum">The type of the enum to be wrapper.</typeparam>
/// <param name="Value">The enum value.</param>
public readonly record struct EnumWrapper<TEnum>(TEnum Value) : ISpanParsable<EnumWrapper<TEnum>>, IValueChoices where TEnum : struct, Enum
{
    /// <summary>
    /// Returns the names of the enum items.
    /// </summary>
    public static string Names => string.Join(", ", Enum.GetNames<TEnum>());

    private static bool IsFlags => typeof(TEnum).IsDefined(typeof(FlagsAttribute), false);

    private static string Error => IsFlags
        ? $"The value must be one or more of: {Names}, separated by commas."
        : $"The value must be one of: {Names}.";

    IReadOnlyList<string> IValueChoices.Choices => Enum.GetNames<TEnum>();

    string IValueChoices.Error => Error;

    /// <inheritdoc cref="Parse(ReadOnlySpan{char}, IFormatProvider?)" />
    public static EnumWrapper<TEnum> Parse(string s, IFormatProvider? provider) => Parse(s.AsSpan(), provider);

    /// <inheritdoc />
    public static bool TryParse(string? s, IFormatProvider? provider, out EnumWrapper<TEnum> result) => TryParse(s.AsSpan(), provider, out result);

    /// <inheritdoc />
    /// <exception cref="ArgumentException">The text is not a value of the enum. The message says which values are possible.</exception>
    public static EnumWrapper<TEnum> Parse(ReadOnlySpan<char> s, IFormatProvider? provider)
        => TryParse(s, provider, out var result) ? result : throw new ArgumentException(Error);

    /// <inheritdoc />
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out EnumWrapper<TEnum> result)
    {
        // Enum.TryParse also accepts any number, and a list of names for every enum.
        if (Enum.TryParse<TEnum>(s, true, out var value) && (IsFlags ? IsCombination(value) : Enum.IsDefined(value) && !s.Contains(',')))
        {
            result = value;
            return true;
        }

        result = default;
        return false;
    }

    /// <summary>
    /// Returns the name of the enum item, or its number when it has no name.
    /// </summary>
    public override string ToString() => Value.ToString();

    // Whether the items that are fully in the value make the whole value.
    private static bool IsCombination(TEnum value)
    {
        var bits = ToBits(value);
        ulong combined = 0;
        foreach (var item in Enum.GetValues<TEnum>())
        {
            var itemBits = ToBits(item);
            if ((itemBits & ~bits) == 0)
            {
                combined |= itemBits;
            }
        }

        return combined == bits;
    }

    private static ulong ToBits(TEnum value) => Unsafe.SizeOf<TEnum>() switch
    {
        1 => Unsafe.As<TEnum, byte>(ref value),
        2 => Unsafe.As<TEnum, ushort>(ref value),
        4 => Unsafe.As<TEnum, uint>(ref value),
        _ => Unsafe.As<TEnum, ulong>(ref value)
    };

    /// <summary>
    /// Implicit conversion from <see cref="EnumWrapper{TEnum}"/> to <typeparamref name="TEnum"/>.
    /// </summary>
    /// <param name="wrapper">The wrapped enum.</param>
    public static implicit operator TEnum(EnumWrapper<TEnum> wrapper) => wrapper.Value;

    /// <summary>
    /// Implicit conversion from <typeparamref name="TEnum"/> to <see cref="EnumWrapper{TEnum}"/>.
    /// </summary>
    /// <param name="value">The enum value to be wrapped.</param>
    public static implicit operator EnumWrapper<TEnum>(TEnum value) => new(value);
}
