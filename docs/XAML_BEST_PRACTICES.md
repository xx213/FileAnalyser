## XAML Best Practices for WPF UserControls

### 1. Header Structure (REQUIRED)
```xml
<UserControl x:Class="FileVault.Desktop.Views.MyControl"
			 xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
			 xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
			 xmlns:converters="clr-namespace:FileVault.Desktop.Converters">
  <!-- No d: namespace for design-time (causes build errors) -->
  <!-- No Height/Width on UserControl (use parent sizing) -->
</UserControl>
```

### 2. StringFormat in XAML (ESCAPING RULES)
❌ WRONG: `StringFormat={0:F1}%` (nested braces break the binding)
❌ WRONG: `StringFormat={0:F1}%` (bare braces)
✅ CORRECT: `StringFormat='{0:F1}%'` (single quotes around entire format string)
✅ CORRECT: No StringFormat if possible - use converter instead

### 3. Code-Behind Structure
```csharp
namespace FileVault.Desktop.Views;

using System.Windows.Controls;

public partial class MyControl : UserControl
{
	public MyControl()
	{
		InitializeComponent();
	}
}
```

### 4. Grid/Panel Best Practices
- Always define RowDefinitions before using Grid.Row
- Always define ColumnDefinitions before using Grid.Column
- Use Row="0" Column="0" at minimum
- StackPanel is simpler for linear layouts

### 5. Binding & Converter Pattern
```xml
<!-- Define converters in Resources -->
<UserControl.Resources>
	<converters:BytesFormatterConverter x:Key="BytesFormatterConverter"/>
	<converters:BoolToVisibilityConverter x:Key="BoolToVisibilityConverter"/>
</UserControl.Resources>

<!-- Use in bindings -->
<TextBlock Text="{Binding TotalBytes, Converter={StaticResource BytesFormatterConverter}}"/>
<Border Visibility="{Binding IsLoading, Converter={StaticResource BoolToVisibilityConverter}}"/>
```

### 6. Common Pitfalls
- ❌ Don't use `d:DesignHeight` or `d:DesignWidth` on UserControl (not supported in .NET)
- ❌ Don't nest binding braces without escaping: `{Binding X, StringFormat={0:F1}}`
- ❌ Don't forget InitializeComponent() in code-behind constructor
- ❌ Don't use unescaped `%` inside StringFormat
- ✅ Use converters for complex formatting (cleaner than StringFormat)
- ✅ Keep XAML clean by moving logic to converters/ViewModel

### 7. Simple StringFormat Examples
```xml
<!-- Percentage: use single quotes -->
Text="{Binding Value, StringFormat='{0:F1}%'}"

<!-- Number format: use single quotes -->
Text="{Binding Count, StringFormat='{0:N0}'}"

<!-- Currency: use single quotes -->
Text="{Binding Price, StringFormat='{0:C2}'}"
```

### 8. Converter Pattern (Preferred for Complex Cases)
Instead of:
```xml
StringFormat='{0:F1}%'
```

Use:
```xml
Converter={StaticResource BytesFormatterConverter}
```
And define in code-behind converter class.

---

### Action: Use this guide for all XAML work in this session.
