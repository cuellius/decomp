// Copyright (c) Ben A Adams. All rights reserved.
// Licensed under the Apache License, Version 2.0. See License.txt in the project root for license information.

#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;

namespace Decomp.ThirdParty.Ben.Demystifier;

public sealed partial class EnhancedStackTrace : StackTrace, IEnumerable<EnhancedStackFrame>
{
    public static EnhancedStackTrace Current() => new(new StackTrace(1 /* skip this one frame */, true));

    private readonly IList<EnhancedStackFrame> _frames;

    // Summary:
    //     Initializes a new instance of the System.Diagnostics.StackTrace class using the
    //     provided exception object.
    //
    // Parameters:
    //   e:
    //     The exception object from which to construct the stack trace.
    //
    // Exceptions:
    //   T:System.ArgumentNullException:
    //     The parameter e is null.
    public EnhancedStackTrace(Exception e)
    {
        ArgumentNullException.ThrowIfNull(e, nameof(e));
        _frames = GetFrames(e);
    }
    
    public EnhancedStackTrace(StackTrace stackTrace)
    {
        ArgumentNullException.ThrowIfNull(stackTrace, nameof(stackTrace));
        _frames = GetFrames(stackTrace);
    }

    /// <summary>
    /// Gets the number of frames in the stack trace.
    /// </summary>
    /// <returns>The number of frames in the stack trace.</returns>
    public override int FrameCount => _frames.Count;

    /// <summary>
    /// Gets the specified stack frame.
    /// </summary>
    /// <param name="index">The index of the stack frame requested.</param>
    /// <returns>The specified stack frame.</returns>
    public override StackFrame GetFrame(int index) => _frames[index];

    /// <summary>
    ///     Returns a copy of all stack frames in the current stack trace.
    /// </summary>
    /// <returns>
    ///     An array of type System.Diagnostics.StackFrame representing the function calls
    ///     in the stack trace.
    /// </returns>
    public override EnhancedStackFrame[] GetFrames() => _frames.ToArray();

    /// <summary>
    /// Builds a readable representation of the stack trace.
    /// </summary>
    /// <returns>A readable representation of the stack trace.</returns>
    public override string ToString()
    {
        if (/*_frames == null || */ _frames.Count == 0) return "";

        var sb = new StringBuilder();
        Append(sb);
        return sb.ToString();
    }


    internal void Append(StringBuilder sb)
    {
        var count = _frames.Count;

        for (var i = 0; i < count; i++)
        {
            if (i > 0)
                sb.Append(Environment.NewLine);

            var frame = _frames[i];

            sb.Append("   at ");
            frame.MethodInfo.Append(sb);
                
            if (frame.GetFileName() is {} fileName
                // IsNullOrEmpty alone wasn't enough to disable the null warning
                && !string.IsNullOrEmpty(fileName))
            {
                sb.Append(" in ");
                sb.Append(TryGetFullPath(fileName));
            }

            var lineNo = frame.GetFileLineNumber();
            if (lineNo == 0) 
                continue;
            sb.Append(":line ");
            sb.Append(lineNo);
        }
    }

    IEnumerator<EnhancedStackFrame> IEnumerable<EnhancedStackFrame>.GetEnumerator() => _frames.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => _frames.GetEnumerator();

    /// <summary>
    /// Tries to convert a given <paramref name="filePath"/> to a full path.
    /// Returns original value if the conversion isn't possible or a given path is relative.
    /// </summary>
    public static string TryGetFullPath(string filePath) =>
        Uri.TryCreate(filePath, UriKind.Absolute, out var uri) && uri.IsFile
            ? Uri.UnescapeDataString(uri.AbsolutePath) : filePath;
}