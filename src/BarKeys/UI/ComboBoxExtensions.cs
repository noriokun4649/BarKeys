using Microsoft.UI.Xaml.Controls;

namespace BarKeys.UI;

/// <summary>選択肢を持つコンボボックスの操作</summary>
internal static class ComboBoxExtensions
{
    public static void SelectValue<T>(this ComboBox comboBox, T value)
    {
        comboBox.SelectedItem = comboBox.Items
            .Cast<Choice<T>>()
            .FirstOrDefault(choice => EqualityComparer<T>.Default.Equals(choice.Value, value));
    }

    public static bool TryGetValue<T>(this ComboBox comboBox, out T? value)
    {
        value = default;
        if (comboBox.SelectedItem is not Choice<T> choice)
        {
            return false;
        }

        value = choice.Value;
        return true;
    }
}
