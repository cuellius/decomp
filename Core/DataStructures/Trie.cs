#nullable enable

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace Decomp.Core.DataStructures;

public class SimpleTrie<T>
{
    private sealed class SimpleTrieNode<TValue>
    {
        public SimpleTrieNode<TValue>?[] Next { get; } = new SimpleTrieNode<TValue>?[27];
        public bool Leaf { get; set; }
        public TValue Value { get; set; } = default!;
    }

    private SimpleTrieNode<T> _root = new();

    public SimpleTrie() { }

    public SimpleTrie(IEnumerable<KeyValuePair<string, T>>? enumerable)
    {
        if (enumerable is null)
            return;

        foreach (var pair in enumerable)
            Add(pair);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int GetCharIndex(char c)
    {
        var lower = (uint)(c | 0x20) - 'a';
        return lower < 26 ? (int)lower : 26;
    }

    public void Add(KeyValuePair<string, T> pair) => Add(pair.Key, pair.Value);

    public void Add(string? key, T value)
    {
        ArgumentNullException.ThrowIfNull(key);

        var node = _root;
        foreach (var t in key)
        {
            var nextIndex = GetCharIndex(t);
            var nextNode = node.Next[nextIndex];
            if (nextNode is null)
            {
                nextNode = new SimpleTrieNode<T>();
                node.Next[nextIndex] = nextNode;
            }
            node = nextNode;
        }

        node.Leaf = true;
        node.Value = value;
    }

    private SimpleTrieNode<T>? FindNode(ReadOnlySpan<char> key)
    {
        var node = _root;
        foreach (var t in key)
        {
            node = node.Next[GetCharIndex(t)];
            if (node is null)
                return null;
        }
        return node;
    }

    public bool ContainsKey(string? key) => key is not null && (FindNode(key)?.Leaf ?? false);

    public T? GetValue(string? key)
    {
        if (key is null)
            return default;

        var node = FindNode(key);
        return node is { Leaf: true } ? node.Value : default;
    }

    public bool TryGetValue(string? key, [MaybeNullWhen(false)] out T value)
    {
        if (key is not null)
        {
            var node = FindNode(key);
            if (node is { Leaf: true })
            {
                value = node.Value;
                return true;
            }
        }

        value = default;
        return false;
    }

    public T? this[string key]
    {
        set => Add(key, value!);
        get => GetValue(key);
    }

    public void Clear() => _root = new SimpleTrieNode<T>();

    public bool Remove(string? key)
    {
        if (key is null)
            return false;

        var node = FindNode(key);
        if (node is not { Leaf: true })
            return false;

        node.Leaf = false;
        node.Value = default!;
        return true;
    }
}
