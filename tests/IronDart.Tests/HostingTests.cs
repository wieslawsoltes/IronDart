// Copyright (c) IronDart Contributors. All rights reserved.
// Licensed under the MIT License.

using IronDart.Hosting;
using Xunit;

namespace IronDart.Tests;

public class HostingTests
{
    [Fact]
    public void DartEngine_CreateScope_ReturnsValidScope()
    {
        using var engine = new DartEngine();
        var scope = engine.CreateScope();

        Assert.NotNull(scope);
    }

    [Fact]
    public void DartScope_SetVariable_CanBeRetrieved()
    {
        using var engine = new DartEngine();
        var scope = engine.CreateScope();

        scope.SetVariable("test", 42);
        var result = scope.GetVariable("test");

        Assert.Equal(42, result);
    }

    [Fact]
    public void DartScope_SetVariable_TypedRetrieval_WorksCorrectly()
    {
        using var engine = new DartEngine();
        var scope = engine.CreateScope();

        scope.SetVariable("test", 42);
        var result = scope.GetVariable<int>("test");

        Assert.Equal(42, result);
    }

    [Fact]
    public void DartScope_ContainsVariable_ReturnsTrueForExisting()
    {
        using var engine = new DartEngine();
        var scope = engine.CreateScope();

        scope.SetVariable("test", 42);

        Assert.True(scope.ContainsVariable("test"));
        Assert.False(scope.ContainsVariable("nonexistent"));
    }

    [Fact]
    public void DartScope_RemoveVariable_RemovesVariable()
    {
        using var engine = new DartEngine();
        var scope = engine.CreateScope();

        scope.SetVariable("test", 42);
        Assert.True(scope.ContainsVariable("test"));

        scope.RemoveVariable("test");
        Assert.False(scope.ContainsVariable("test"));
    }

    [Fact]
    public void DartScope_GetVariableNames_ReturnsAllNames()
    {
        using var engine = new DartEngine();
        var scope = engine.CreateScope();

        scope.SetVariable("a", 1);
        scope.SetVariable("b", 2);
        scope.SetVariable("c", 3);

        var names = scope.GetVariableNames().ToList();

        Assert.Contains("a", names);
        Assert.Contains("b", names);
        Assert.Contains("c", names);
        Assert.Equal(3, names.Count);
    }

    [Fact]
    public void DartScope_DynamicAccess_SetAndGet()
    {
        using var engine = new DartEngine();
        dynamic scope = engine.CreateScope();

        scope.myVar = 100;
        int result = scope.myVar;

        Assert.Equal(100, result);
    }

    [Fact]
    public void DartEngineOptions_Defaults_AreCorrect()
    {
        var options = new DartEngineOptions();

        Assert.Null(options.DartSdkPath);
        Assert.False(options.Debug);
        Assert.True(options.Optimize);
        Assert.Null(options.Output);
        Assert.Null(options.ErrorOutput);
    }

    [Fact]
    public void DartEngine_WithOptions_AcceptsCustomOptions()
    {
        var output = new StringWriter();
        var options = new DartEngineOptions
        {
            Debug = true,
            Optimize = false,
            Output = output
        };

        using var engine = new DartEngine(options);
        Assert.NotNull(engine);
    }

    [Fact]
    public void DartObjectProxy_UnderlyingObject_ReturnsObject()
    {
        var obj = new List<int> { 1, 2, 3 };
        var proxy = new DartObjectProxy(obj);

        Assert.Same(obj, proxy.UnderlyingObject);
    }

    [Fact]
    public void DartObjectProxy_DynamicPropertyAccess_WorksCorrectly()
    {
        var obj = new List<int> { 1, 2, 3 };
        dynamic proxy = new DartObjectProxy(obj);

        int count = proxy.Count;
        Assert.Equal(3, count);
    }

    [Fact]
    public void DartObjectProxy_DynamicMethodCall_WorksCorrectly()
    {
        var obj = new List<int> { 1, 2, 3 };
        dynamic proxy = new DartObjectProxy(obj);

        proxy.Add(4);
        Assert.Equal(4, obj.Count);
    }
}
