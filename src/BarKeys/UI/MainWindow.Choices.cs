using BarKeys.Actions;
using BarKeys.Device;
using BarKeys.Model;

namespace BarKeys.UI;

/// <content>選択肢の準備</content>
public partial class MainWindow
{
    private void InitializeChoices()
    {
        TapTab.Tag = Gesture.Tap;
        DoubleTab.Tag = Gesture.DoubleTap;
        HoldTab.Tag = Gesture.Hold;
        TapTab.IsChecked = true;
        InsertDateButton.Tag = TextTemplate.Date;
        InsertTimeButton.Tag = TextTemplate.Time;
        InsertClipboardButton.Tag = TextTemplate.Clipboard;
        LayerList.ItemsSource = _layerItems;
        SwatchList.ItemsSource = LayerColors.All.Select(ColorItem.Create).ToList();
        MacroList.ItemsSource = _macroItems;
        InitializeActionChoices();
        InitializeOverlayChoices();
    }

    private void InitializeActionChoices()
    {
        TypeBox.ItemsSource = new Choice<ActionType>[]
        {
            new(ActionType.None, "なし"),
            new(ActionType.Hotkey, "ショートカットキー"),
            new(ActionType.Text, "文章を入力"),
            new(ActionType.Open, "Web・アプリ・フォルダーを開く"),
            new(ActionType.Macro, "マクロ"),
            new(ActionType.Layer, "レイヤーを切り替える"),
            new(ActionType.Microphone, "マイクのオン/オフ"),
            new(ActionType.AppVolume, "使用中のアプリの音量"),
            new(ActionType.AudioOutput, "音の出力先を切り替える"),
            new(ActionType.Timer, "タイマー"),
        };
        VolumeBox.ItemsSource = new Choice<string>[]
        {
            new(nameof(AppVolumeChange.Up), "上げる"),
            new(nameof(AppVolumeChange.Down), "下げる"),
            new(nameof(AppVolumeChange.Mute), "ミュートの切り替え"),
        };
        SpecialKeyBox.ItemsSource = KeyNames.SpecialKeys
            .Select(definition => new Choice<int>(definition.VirtualKey, definition.DisplayName))
            .ToList();
    }

    private void InitializeOverlayChoices()
    {
        OverlayBox.ItemsSource = new Choice<OverlayMode>[]
        {
            new(OverlayMode.OnUse, "使ったときだけ表示"),
            new(OverlayMode.Always, "常に表示"),
            new(OverlayMode.Off, "表示しない"),
        };
        PositionBox.ItemsSource = new Choice<OverlayPosition>[]
        {
            new(OverlayPosition.BottomRight, "右下"),
            new(OverlayPosition.BottomCenter, "下中央"),
            new(OverlayPosition.BottomLeft, "左下"),
            new(OverlayPosition.TopRight, "右上"),
            new(OverlayPosition.MiddleRight, "右中央"),
            new(OverlayPosition.MiddleLeft, "左中央"),
            new(OverlayPosition.TopCenter, "上中央"),
            new(OverlayPosition.TopLeft, "左上"),
        };
    }
}
