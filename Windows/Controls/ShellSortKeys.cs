using System;

namespace Decomp.Windows.Controls;

internal static class ShellSortKeys
{
    // PKEY_ItemNameDisplay: {B725F130-47EF-101A-A5F1-02608C9EEBAC}, pid = 10
    public static readonly PropertyKey Name = new()
    {
        FormatId = new Guid("B725F130-47EF-101A-A5F1-02608C9EEBAC"),
        PropertyId = 10
    };

    // PKEY_DateModified: {B725F130-47EF-101A-A5F1-02608C9EEBAC}, pid = 14
    public static readonly PropertyKey DateModified = new()
    {
        FormatId = new Guid("B725F130-47EF-101A-A5F1-02608C9EEBAC"),
        PropertyId = 14
    };

    // PKEY_ItemTypeText: {B725F130-47EF-101A-A5F1-02608C9EEBAC}, pid = 4
    public static readonly PropertyKey Type = new()
    {
        FormatId = new Guid("B725F130-47EF-101A-A5F1-02608C9EEBAC"),
        PropertyId = 4
    };

    // PKEY_Size: {B725F130-47EF-101A-A5F1-02608C9EEBAC}, pid = 12
    public static readonly PropertyKey Size = new()
    {
        FormatId = new Guid("B725F130-47EF-101A-A5F1-02608C9EEBAC"),
        PropertyId = 12
    };
}
