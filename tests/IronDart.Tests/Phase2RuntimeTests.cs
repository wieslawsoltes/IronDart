// Copyright (c) IronDart Contributors. All rights reserved.
// Licensed under the MIT License.

using IronDart.Runtime.Core;
using Xunit;

namespace IronDart.Tests;

public class Phase2RuntimeTests
{
    #region PrimitiveBridge Tests

    [Fact]
    public void IntParse_WithValidString_ReturnsLong()
    {
        Assert.Equal(42L, PrimitiveBridge.IntParse("42"));
        Assert.Equal(-100L, PrimitiveBridge.IntParse("-100"));
        Assert.Equal(0L, PrimitiveBridge.IntParse("0"));
    }

    [Fact]
    public void IntParse_WithRadix_ReturnsCorrectValue()
    {
        Assert.Equal(255L, PrimitiveBridge.IntParse("ff", 16));
        Assert.Equal(7L, PrimitiveBridge.IntParse("111", 2));
        Assert.Equal(63L, PrimitiveBridge.IntParse("77", 8));
    }

    [Fact]
    public void IntTruncDiv_DividesCorrectly()
    {
        Assert.Equal(3L, PrimitiveBridge.IntTruncDiv(10, 3));
        Assert.Equal(-3L, PrimitiveBridge.IntTruncDiv(-10, 3));
        Assert.Equal(-3L, PrimitiveBridge.IntTruncDiv(10, -3));
        Assert.Equal(3L, PrimitiveBridge.IntTruncDiv(-10, -3));
    }

    [Fact]
    public void IntModulo_AlwaysNonNegative()
    {
        Assert.Equal(1L, PrimitiveBridge.IntModulo(10, 3));
        Assert.Equal(2L, PrimitiveBridge.IntModulo(-10, 3)); // Dart modulo is always non-negative
        Assert.Equal(1L, PrimitiveBridge.IntModulo(10, -3));
    }

    [Fact]
    public void IntBitOperations_WorkCorrectly()
    {
        Assert.Equal(0b1000L, PrimitiveBridge.IntBitAnd(0b1010, 0b1100));
        Assert.Equal(0b1110L, PrimitiveBridge.IntBitOr(0b1010, 0b1100));
        Assert.Equal(0b0110L, PrimitiveBridge.IntBitXor(0b1010, 0b1100));
        Assert.Equal(~5L, PrimitiveBridge.IntBitNot(5));
    }

    [Fact]
    public void IntToRadixString_FormatsCorrectly()
    {
        Assert.Equal("ff", PrimitiveBridge.IntToRadixString(255, 16));
        Assert.Equal("1010", PrimitiveBridge.IntToRadixString(10, 2));
        Assert.Equal("77", PrimitiveBridge.IntToRadixString(63, 8));
    }

    [Fact]
    public void DoubleParse_WithValidString_ReturnsDouble()
    {
        Assert.Equal(3.14, PrimitiveBridge.DoubleParse("3.14"));
        Assert.Equal(-2.5, PrimitiveBridge.DoubleParse("-2.5"));
        Assert.True(double.IsNaN(PrimitiveBridge.DoubleParse("nan")));
        Assert.True(double.IsPositiveInfinity(PrimitiveBridge.DoubleParse("infinity")));
    }

    [Fact]
    public void DoubleToStringAsFixed_FormatsCorrectly()
    {
        Assert.Equal("3.14", PrimitiveBridge.DoubleToStringAsFixed(3.14159, 2));
        Assert.Equal("3.1416", PrimitiveBridge.DoubleToStringAsFixed(3.14159, 4));
    }

    [Fact]
    public void StringConcat_ConcatenatesStrings()
    {
        Assert.Equal("HelloWorld", PrimitiveBridge.StringConcat("Hello", "World"));
        Assert.Equal("", PrimitiveBridge.StringConcat("", ""));
    }

    [Fact]
    public void StringMultiply_RepeatsString()
    {
        Assert.Equal("aaa", PrimitiveBridge.StringMultiply("a", 3));
        Assert.Equal("abab", PrimitiveBridge.StringMultiply("ab", 2));
        Assert.Equal("", PrimitiveBridge.StringMultiply("x", 0));
    }

    [Fact]
    public void StringFromCharCodes_CreatesString()
    {
        var codes = new[] { 72, 101, 108, 108, 111 }; // "Hello"
        Assert.Equal("Hello", PrimitiveBridge.StringFromCharCodes(codes));
    }

    [Fact]
    public void BoolParse_ParsesCorrectly()
    {
        Assert.True(PrimitiveBridge.BoolParse("true"));
        Assert.False(PrimitiveBridge.BoolParse("false"));
        Assert.Throws<FormatException>(() => PrimitiveBridge.BoolParse("yes"));
    }

    #endregion

    #region DartList Tests

    [Fact]
    public void DartList_Add_AppendsElements()
    {
        var list = new DartList<int>();
        list.Add(1);
        list.Add(2);
        list.Add(3);
        Assert.Equal(3, list.Length);
        Assert.Equal(new[] { 1, 2, 3 }, list.ToArray());
    }

    [Fact]
    public void DartList_First_ReturnsFirstElement()
    {
        var list = new DartList<string>(new[] { "a", "b", "c" });
        Assert.Equal("a", list.First);
    }

    [Fact]
    public void DartList_Last_ReturnsLastElement()
    {
        var list = new DartList<string>(new[] { "a", "b", "c" });
        Assert.Equal("c", list.Last);
    }

    [Fact]
    public void DartList_Single_ThrowsIfNotOne()
    {
        var empty = new DartList<int>();
        var many = new DartList<int>(new[] { 1, 2 });
        var one = new DartList<int>(new[] { 42 });
        
        Assert.Throws<InvalidOperationException>(() => empty.Single);
        Assert.Throws<InvalidOperationException>(() => many.Single);
        Assert.Equal(42, one.Single);
    }

    [Fact]
    public void DartList_Filled_CreatesFilledList()
    {
        var list = DartList<int>.Filled(5, 42);
        Assert.Equal(5, list.Length);
        Assert.All(list, x => Assert.Equal(42, x));
    }

    [Fact]
    public void DartList_Generate_CreatesGeneratedList()
    {
        var list = DartList<int>.Generate(5, i => i * 2);
        Assert.Equal(new[] { 0, 2, 4, 6, 8 }, list.ToArray());
    }

    [Fact]
    public void DartList_RemoveLast_RemovesAndReturnsLast()
    {
        var list = new DartList<int>(new[] { 1, 2, 3 });
        var last = list.RemoveLast();
        Assert.Equal(3, last);
        Assert.Equal(2, list.Length);
    }

    [Fact]
    public void DartList_Sublist_ReturnsSublist()
    {
        var list = new DartList<int>(new[] { 0, 1, 2, 3, 4 });
        var sub = list.Sublist(1, 4);
        Assert.Equal(new[] { 1, 2, 3 }, sub.ToArray());
    }

    [Fact]
    public void DartList_Reversed_ReturnsReversedEnumerable()
    {
        var list = new DartList<int>(new[] { 1, 2, 3 });
        Assert.Equal(new[] { 3, 2, 1 }, list.Reversed.ToArray());
    }

    [Fact]
    public void DartList_Shuffle_ChangesOrder()
    {
        var list = new DartList<int>(Enumerable.Range(0, 100));
        var original = list.ToList(true);
        list.Shuffle(new Random(42));
        Assert.NotEqual(original.ToArray(), list.ToArray());
        Assert.Equal(original.OrderBy(x => x), list.OrderBy(x => x));
    }

    [Fact]
    public void DartList_Join_JoinsElements()
    {
        var list = new DartList<string>(new[] { "a", "b", "c" });
        Assert.Equal("a,b,c", list.Join(","));
        Assert.Equal("abc", list.Join(""));
    }

    #endregion

    #region DartMap Tests

    [Fact]
    public void DartMap_AddAndRetrieve_Works()
    {
        var map = new DartMap<string, int>();
        map["one"] = 1;
        map["two"] = 2;
        Assert.Equal(1, map["one"]);
        Assert.Equal(2, map["two"]);
    }

    [Fact]
    public void DartMap_ContainsKey_ReturnsCorrectly()
    {
        var map = new DartMap<string, int> { ["a"] = 1 };
        Assert.True(map.ContainsKey("a"));
        Assert.False(map.ContainsKey("b"));
    }

    [Fact]
    public void DartMap_ContainsValue_ReturnsCorrectly()
    {
        var map = new DartMap<string, int> { ["a"] = 1 };
        Assert.True(map.ContainsValue(1));
        Assert.False(map.ContainsValue(2));
    }

    [Fact]
    public void DartMap_FromIterables_CreatesMap()
    {
        var keys = new[] { "a", "b", "c" };
        var values = new[] { 1, 2, 3 };
        var map = DartMap<string, int>.FromIterables(keys, values);
        Assert.Equal(1, map["a"]);
        Assert.Equal(2, map["b"]);
        Assert.Equal(3, map["c"]);
    }

    [Fact]
    public void DartMap_PutIfAbsent_AddsIfMissing()
    {
        var map = new DartMap<string, int> { ["existing"] = 1 };
        var val1 = map.PutIfAbsent("existing", () => 99);
        var val2 = map.PutIfAbsent("new", () => 42);
        Assert.Equal(1, val1);
        Assert.Equal(42, val2);
        Assert.Equal(42, map["new"]);
    }

    [Fact]
    public void DartMap_Update_UpdatesValue()
    {
        var map = new DartMap<string, int> { ["count"] = 5 };
        var result = map.Update("count", v => v + 1);
        Assert.Equal(6, result);
        Assert.Equal(6, map["count"]);
    }

    [Fact]
    public void DartMap_Entries_ReturnsAllEntries()
    {
        var map = new DartMap<string, int> { ["a"] = 1, ["b"] = 2 };
        var entries = map.Entries.ToList();
        Assert.Equal(2, entries.Count);
        Assert.Contains(entries, e => e.Key == "a" && e.Value == 1);
        Assert.Contains(entries, e => e.Key == "b" && e.Value == 2);
    }

    #endregion

    #region DartSet Tests

    [Fact]
    public void DartSet_Add_AddsUniqueElements()
    {
        var set = new DartSet<int>();
        Assert.True(set.Add(1));
        Assert.True(set.Add(2));
        Assert.False(set.Add(1)); // Duplicate
        Assert.Equal(2, set.Length);
    }

    [Fact]
    public void DartSet_Contains_ReturnsCorrectly()
    {
        var set = new DartSet<string>(new[] { "apple", "banana" });
        Assert.Contains("apple", (ISet<string>)set);
        Assert.DoesNotContain("cherry", (ISet<string>)set);
    }

    [Fact]
    public void DartSet_Union_ReturnsUnion()
    {
        var set1 = new DartSet<int>(new[] { 1, 2, 3 });
        var set2 = new DartSet<int>(new[] { 2, 3, 4 });
        var union = set1.Union(set2);
        Assert.Equal(new[] { 1, 2, 3, 4 }, union.OrderBy(x => x).ToArray());
    }

    [Fact]
    public void DartSet_Intersection_ReturnsIntersection()
    {
        var set1 = new DartSet<int>(new[] { 1, 2, 3 });
        var set2 = new DartSet<int>(new[] { 2, 3, 4 });
        var intersection = set1.Intersection(set2);
        Assert.Equal(new[] { 2, 3 }, intersection.OrderBy(x => x).ToArray());
    }

    [Fact]
    public void DartSet_Difference_ReturnsDifference()
    {
        var set1 = new DartSet<int>(new[] { 1, 2, 3 });
        var set2 = new DartSet<int>(new[] { 2, 3, 4 });
        var difference = set1.Difference(set2);
        Assert.Equal(new[] { 1 }, difference.ToArray());
    }

    [Fact]
    public void DartSet_ContainsAll_ReturnsCorrectly()
    {
        var set = new DartSet<int>(new[] { 1, 2, 3, 4, 5 });
        Assert.True(set.ContainsAll(new[] { 1, 3, 5 }));
        Assert.False(set.ContainsAll(new[] { 1, 6 }));
    }

    #endregion

    #region AsyncBridge Tests

    [Fact]
    public async Task AsyncBridge_FutureValue_ReturnsCompletedTask()
    {
        var task = AsyncBridge.FutureValue(42);
        Assert.True(task.IsCompleted);
        Assert.Equal(42, await task);
    }

    [Fact]
    public async Task AsyncBridge_FutureDelayed_DelaysExecution()
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        await AsyncBridge.FutureDelayed(Duration.FromMilliseconds(50));
        sw.Stop();
        Assert.True(sw.ElapsedMilliseconds >= 40); // Allow some tolerance
    }

    [Fact]
    public async Task AsyncBridge_FutureWait_WaitsForAll()
    {
        var tasks = new[]
        {
            Task.FromResult(1),
            Task.FromResult(2),
            Task.FromResult(3)
        };
        var results = await AsyncBridge.FutureWait(tasks);
        Assert.Equal(new[] { 1, 2, 3 }, results);
    }

    [Fact]
    public async Task DartCompleter_Complete_SetsFutureResult()
    {
        var completer = AsyncBridge.CreateCompleter<string>();
        Assert.False(completer.IsCompleted);
        
        completer.Complete("done");
        
        Assert.True(completer.IsCompleted);
        Assert.Equal("done", await completer.Future);
    }

    [Fact]
    public void DartCompleter_CompleteError_SetsFutureException()
    {
        var completer = AsyncBridge.CreateCompleter<int>();
        completer.CompleteError(new InvalidOperationException("test error"));
        
        Assert.True(completer.IsCompleted);
        Assert.True(completer.Future.IsFaulted);
    }

    [Fact]
    public void DartTimer_Cancel_StopsTimer()
    {
        var count = 0;
        var timer = AsyncBridge.CreateTimer(Duration.FromMilliseconds(10), () => count++);
        timer.Cancel();
        Thread.Sleep(50);
        Assert.Equal(0, count);
    }

    #endregion

    #region Duration Tests

    [Fact]
    public void Duration_Arithmetic_WorksCorrectly()
    {
        var d1 = Duration.FromSeconds(10);
        var d2 = Duration.FromSeconds(5);
        
        Assert.Equal(Duration.FromSeconds(15), d1 + d2);
        Assert.Equal(Duration.FromSeconds(5), d1 - d2);
        Assert.Equal(Duration.FromSeconds(20), d1 * 2);
        Assert.Equal(Duration.FromSeconds(5), d1 / 2);
    }

    [Fact]
    public void Duration_Comparisons_WorkCorrectly()
    {
        var shorter = Duration.FromSeconds(5);
        var longer = Duration.FromSeconds(10);
        
        Assert.True(shorter < longer);
        Assert.True(longer > shorter);
        Assert.True(shorter <= longer);
        Assert.True(longer >= shorter);
        Assert.True(shorter != longer);
        Assert.Equal(Duration.FromSeconds(5), shorter);
    }

    [Fact]
    public void Duration_ToTimeSpan_Converts()
    {
        var duration = Duration.FromMilliseconds(1500);
        var timeSpan = duration.ToTimeSpan();
        Assert.Equal(TimeSpan.FromMilliseconds(1500), timeSpan);
    }

    #endregion
}
