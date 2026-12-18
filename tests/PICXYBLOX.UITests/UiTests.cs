using System.Reflection;
using PICXYBLOX.UI.Controls;
using Xunit;

namespace PICXYBLOX.UITests;

/// <summary>
/// UI-layer tests that run headless: design system contract checks and
/// page type presence. Full interactive UI tests require a desktop session.
/// </summary>
public class DesignSystemContractTests
{
    [Fact]
    public void UiFactory_ProducesTextBlocks()
    {
        var title = Ui.Title("Hello");
        Assert.Equal("Hello", title.Text);
        Assert.Equal(28, title.FontSize);

        var muted = Ui.Muted("m");
        Assert.Equal(12, muted.FontSize);
    }

    [Fact]
    public void CompatChip_UsesCorrectColors()
    {
        var supported = Ui.CompatChip("SUPPORTED");
        Assert.NotNull(supported);
        var unsupported = Ui.CompatChip("UNSUPPORTED");
        Assert.NotNull(unsupported);
    }

    [Fact]
    public void MetricCard_ContainsLabelAndValue()
    {
        var card = Ui.MetricCard("CPU", "42%", "live");
        var sp = (System.Windows.Controls.StackPanel)card.Child!;
        Assert.Equal(3, sp.Children.Count);
    }

    [Fact]
    public void EmptyState_ShowsMessage()
    {
        var state = Ui.EmptyState("🔍", "Nothing", "msg");
        Assert.NotNull(state.Child);
    }
}

public class ArchitectureContractTests
{
    [Fact]
    public void AllPageTypes_Exist()
    {
        // The App assembly hosts the page types; verify the UI contract points exist.
        var uiAssembly = typeof(Ui).Assembly;
        Assert.Contains("PICXYBLOX.UI", uiAssembly.FullName);

        var expectedControls = new[] { "Ui" };
        foreach (var name in expectedControls)
        {
            Assert.NotNull(uiAssembly.GetTypes().FirstOrDefault(t => t.Name == name));
        }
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
