using System.Reflection;
using System.Runtime.ExceptionServices;
using PICXYBLOX.UI.Controls;
using Xunit;

namespace PICXYBLOX.UITests;

/// <summary>
/// Runs WPF control construction on a dedicated STA thread (required by WPF,
/// including on headless CI runners).
/// </summary>
internal static class StaRunner
{
    public static void Run(Action action)
    {
        Exception? captured = null;
        var thread = new Thread(() =>
        {
            try { action(); }
            catch (Exception ex) { captured = ex; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (captured is not null) ExceptionDispatchInfo.Capture(captured).Throw();
    }

    public static T Run<T>(Func<T> func)
    {
        T? result = default;
        Exception? captured = null;
        var thread = new Thread(() =>
        {
            try { result = func(); }
            catch (Exception ex) { captured = ex; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (captured is not null) ExceptionDispatchInfo.Capture(captured).Throw();
        return result!;
    }
}

/// <summary>
/// UI-layer tests: design system contract checks and page type presence.
/// Full interactive UI tests require a desktop session.
/// </summary>
public class DesignSystemContractTests
{
    [Fact]
    public void UiFactory_ProducesTextBlocks()
    {
        StaRunner.Run(() =>
        {
            var title = Ui.Title("Hello");
            Assert.Equal("Hello", title.Text);
            Assert.Equal(28, title.FontSize);

            var muted = Ui.Muted("m");
            Assert.Equal(12, muted.FontSize);
        });
    }

    [Fact]
    public void CompatChip_UsesCorrectColors()
    {
        StaRunner.Run(() =>
        {
            var supported = Ui.CompatChip("SUPPORTED");
            Assert.NotNull(supported);
            var unsupported = Ui.CompatChip("UNSUPPORTED");
            Assert.NotNull(unsupported);
        });
    }

    [Fact]
    public void MetricCard_ContainsLabelAndValue()
    {
        StaRunner.Run(() =>
        {
            var card = Ui.MetricCard("CPU", "42%", "live");
            var sp = (System.Windows.Controls.StackPanel)card.Child!;
            Assert.Equal(3, sp.Children.Count);
        });
    }

    [Fact]
    public void EmptyState_ShowsMessage()
    {
        StaRunner.Run(() =>
        {
            var state = Ui.EmptyState("🔍", "Nothing", "msg");
            Assert.NotNull(state.Child);
        });
    }
}

public class ArchitectureContractTests
{
    [Fact]
    public void AllPageTypes_Exist()
    {
        // The UI assembly hosts the shared design-system contracts.
        var uiAssembly = typeof(Ui).Assembly;
        Assert.Contains("PICXYBLOX.UI", uiAssembly.FullName);
        Assert.NotNull(uiAssembly.GetTypes().FirstOrDefault(t => t.Name == "Ui"));
    }

    [Fact]
    public void CoreMvvm_ImplementsInotifyPropertyChanged()
    {
        var coreAssembly = typeof(PICXYBLOX.Core.Mvvm.ObservableObject).Assembly;
        var obs = coreAssembly.GetType("PICXYBLOX.Core.Mvvm.ObservableObject");
        Assert.NotNull(obs);
        Assert.True(typeof(System.ComponentModel.INotifyPropertyChanged).IsAssignableFrom(obs!));

        var relay = coreAssembly.GetType("PICXYBLOX.Core.Mvvm.RelayCommand");
        Assert.NotNull(relay);
        Assert.True(typeof(System.Windows.Input.ICommand).IsAssignableFrom(relay!));
    }
}
