// Copyright (c) Alexandre Mutel. All rights reserved.
// Licensed under the BSD-Clause 2 license.
// See license.txt file in the project root for full license information.

using System.Collections.Generic;

namespace XenoAtom.CommandLine;

/// <summary>
/// Implemented by what limits the values of an option or argument to a known list: an enum or <see cref="Validate.OneOf{T}"/>.
/// The list is what completions offer and what the error of a wrong value names.
/// </summary>
internal interface IValueChoices
{
    IReadOnlyList<string> Choices { get; }

    string Error { get; }

    /// <summary>
    /// Finds the choices of a value. The ones of the validator come first, as they can be fewer than the ones of the type.
    /// </summary>
    static IValueChoices? Find<T>(OptionValidator<T>? validate) => validate?.Target as IValueChoices ?? default(T) as IValueChoices;

    static ValueCompleter? CreateCompleter(IValueChoices? choices) => choices is null ? null : (_, _) => choices.Choices;
}
