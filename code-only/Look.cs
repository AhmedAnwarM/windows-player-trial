using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media;
using Windows.UI;
using WinRT;

namespace CodeOnly;

/// <summary>Colours for each theme and a button's own look, without a markup file.</summary>
internal static class Look
{
    public static readonly Color DarkPage = Color.FromArgb(255, 20, 30, 40);
    public static readonly Color LightPage = Color.FromArgb(255, 240, 230, 220);
    public static readonly Color Resting = Color.FromArgb(255, 200, 60, 60);
    public static readonly Color Hovered = Color.FromArgb(255, 60, 160, 80);

    public static ResourceDictionary Colours() => new()
    {
        ThemeDictionaries =
        {
            ["Light"] = new ResourceDictionary { ["Page"] = new SolidColorBrush(LightPage) },
            ["Default"] = new ResourceDictionary { ["Page"] = new SolidColorBrush(DarkPage) },
        },
    };

    [DynamicWindowsRuntimeCast(typeof(Style))]
    public static Style Button() => (Style)XamlReader.Load("""
        <Style xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml" TargetType="Button">
          <Setter Property="UseSystemFocusVisuals" Value="True" />
          <Setter Property="Template">
            <Setter.Value>
              <ControlTemplate TargetType="Button">
                <Border x:Name="Shape" CornerRadius="16" Padding="24,12" Background="#C83C3C">
                  <VisualStateManager.VisualStateGroups>
                    <VisualStateGroup x:Name="CommonStates">
                      <VisualState x:Name="Normal" />
                      <VisualState x:Name="PointerOver"><VisualState.Setters><Setter Target="Shape.Background" Value="#3CA050" /></VisualState.Setters></VisualState>
                      <VisualState x:Name="Pressed" />
                    </VisualStateGroup>
                  </VisualStateManager.VisualStateGroups>
                  <ContentPresenter Content="{TemplateBinding Content}" Foreground="White" />
                </Border>
              </ControlTemplate>
            </Setter.Value>
          </Setter>
        </Style>
        """);

    [DynamicWindowsRuntimeCast(typeof(Style))]
    public static Style Page() => (Style)XamlReader.Load("""
        <Style xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" TargetType="Grid">
          <Setter Property="Background" Value="{ThemeResource Page}" />
        </Style>
        """);
}
