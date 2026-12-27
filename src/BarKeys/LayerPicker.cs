using BarKeys.Device;
using BarKeys.Model;
using BarKeys.UI;
using Microsoft.UI.Xaml;

namespace BarKeys;

/// <summary>レイヤーの選択画面の進行</summary>
internal sealed class LayerPicker
{
    private const int NoPage = -1;

    private static readonly TimeSpan s_timeout = TimeSpan.FromSeconds(5);

    /// <summary>触れた選択肢を光らせてから切り替えるまでの時間</summary>
    private static readonly TimeSpan s_pickDelay = TimeSpan.FromMilliseconds(150);

    private readonly AppConfig _config;
    private readonly LayerController _layers;
    private readonly OverlayWindow _overlay;
    private readonly DispatcherTimer _timeoutTimer = new() { Interval = s_timeout };
    private readonly DispatcherTimer _pickTimer = new() { Interval = s_pickDelay };
    private int _page = NoPage;
    private Layer? _pickedLayer;

    public LayerPicker(AppConfig config, LayerController layers, OverlayWindow overlay)
    {
        _config = config;
        _layers = layers;
        _overlay = overlay;
        _timeoutTimer.Tick += (_, _) => Close();
        _pickTimer.Tick += (_, _) => SelectPickedLayer();
    }

    public bool IsOpen => _page != NoPage;

    /// <summary>選択後、切り替わるまでの状態</summary>
    public bool IsPicked => _pickedLayer is not null;

    private bool HasNextPage => (_page + 1) * BarKeyMap.KeyCount < _config.Layers.Count;

    public void Open()
    {
        _page = 0;
        Show();
    }

    /// <summary>続きの表示。最後のときは終了</summary>
    public void ShowNextPage()
    {
        if (!HasNextPage)
        {
            Close();
            return;
        }

        _page++;
        Show();
    }

    /// <summary>触れたキーの選択肢への切り替え。空の枠のときは終了</summary>
    public void Pick(BarKey key)
    {
        int index = (_page * BarKeyMap.KeyCount) + (int)key;
        if (index >= _config.Layers.Count)
        {
            Close();
            return;
        }

        _pickedLayer = _config.Layers[index];
        Show();
        _pickTimer.Start();
    }

    public void Close()
    {
        _timeoutTimer.Stop();
        _pickTimer.Stop();
        _pickedLayer = null;
        if (IsOpen)
        {
            _page = NoPage;
            _overlay.Settle();
        }
    }

    private void Show()
    {
        List<Layer> page = [.. _config.Layers.Skip(_page * BarKeyMap.KeyCount).Take(BarKeyMap.KeyCount)];
        _overlay.ShowPicker(page, _layers.Current, _pickedLayer, HasNextPage);
        _timeoutTimer.Stop();
        _timeoutTimer.Start();
    }

    private void SelectPickedLayer()
    {
        Layer? layer = _pickedLayer;
        Close();
        if (layer is not null)
        {
            _layers.Select(layer.Id);
            _overlay.ShowLayer(_layers.Current);
        }
    }
}
