using Xunit;
using AirToolkit.ViewModels;

namespace AirToolkit.Tests;

public sealed class MvvmCommandTests
{
    [Fact]
    public void RelayCommand_RespectsCanExecuteAndExecutes()
    {
        var calls = 0; var allowed = false;
        var command = new RelayCommand(() => calls++, () => allowed);
        Assert.False(command.CanExecute(null));
        command.Execute(null);
        Assert.Equal(0, calls);
        allowed = true;
        Assert.True(command.CanExecute(null));
        command.Execute(null);
        Assert.Equal(1, calls);
    }

    [Fact]
    public void TypedRelayCommand_PassesCommandParameter()
    {
        string? received = null;
        var command = new RelayCommand<string>(value => received = value);
        command.Execute("document.pdf");
        Assert.Equal("document.pdf", received);
    }

    [Fact]
    public async Task AsyncRelayCommand_PreventsConcurrentExecution()
    {
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var command = new AsyncRelayCommand(async _ => { started.SetResult(); await release.Task; });
        var run = command.ExecuteAsync();
        await started.Task;
        Assert.False(command.CanExecute(null));
        release.SetResult();
        await run;
        Assert.True(command.CanExecute(null));
    }
}
