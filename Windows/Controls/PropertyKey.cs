using System;
using System.Runtime.InteropServices;

namespace Decomp.Windows.Controls;

[StructLayout(LayoutKind.Sequential)]
public struct PropertyKey : IEquatable<PropertyKey>
{
    public Guid FormatId { get; set; }
    public uint PropertyId { get; set; }

    public bool Equals(PropertyKey other) => FormatId.Equals(other.FormatId) && PropertyId == other.PropertyId;
    public override bool Equals(object obj) => obj is PropertyKey other && Equals(other);

    public override int GetHashCode() => HashCode.Combine(FormatId, PropertyId);

    public static bool operator ==(PropertyKey left, PropertyKey right) => left.Equals(right);
    public static bool operator !=(PropertyKey left, PropertyKey right) => !left.Equals(right);
}
