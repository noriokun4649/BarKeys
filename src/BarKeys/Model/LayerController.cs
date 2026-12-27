namespace BarKeys.Model;

/// <summary>使用中のレイヤーの管理</summary>
public sealed class LayerController(AppConfig config)
{
    private string _manualId = config.CurrentLayer;
    private string? _automaticId;

    /// <summary>1回だけ使うレイヤー</summary>
    private string? _onceId;
    private string? _foregroundApp;

    /// <summary>次のアプリ切替までの手動選択の優先</summary>
    private bool _isManualHeld;
    private LayerSelection _selectionBeforeNext = new(config.CurrentLayer, null);

    public event Action? Changed;

    public Layer Current => Find(_onceId) ?? Find(_automaticId) ?? ManualLayer;

    public bool IsOnce => Find(_onceId) is not null;

    public bool IsAutomatic => !IsOnce && Find(_automaticId) is not null;

    private Layer ManualLayer => Find(_manualId) ?? config.Layers[0];

    /// <summary>次の巡回対象のレイヤー</summary>
    public static Layer? GetNext(Layer current, IReadOnlyList<Layer> layers)
    {
        IEnumerable<Layer> following = layers.SkipWhile(layer => layer != current).Skip(1);
        return following.Concat(layers).FirstOrDefault(layer => layer.InCycle);
    }

    public void Select(string id)
    {
        if (Find(id) is null)
        {
            return;
        }

        Update(() =>
        {
            SetManual(id);
            _automaticId = null;
            _onceId = null;
            _isManualHeld = true;
        });
    }

    /// <summary>1回だけの切替。設定への保存なし</summary>
    public void SelectOnce(string id)
    {
        if (Find(id) is { } layer && layer != Current)
        {
            Update(() => _onceId = id);
        }
    }

    /// <summary>1回だけの切替の終了</summary>
    public void EndOnce()
    {
        Update(() => _onceId = null);
    }

    /// <remarks>1回だけの切替中は、元のレイヤーへの復帰のみ</remarks>
    public void SelectNext()
    {
        bool wasOnce = IsOnce;
        EndOnce();

        string manualId = _manualId;
        if (!IsAutomatic)
        {
            manualId = Current.Id;
        }

        _selectionBeforeNext = new LayerSelection(manualId, _automaticId);
        if (!wasOnce && GetNext(Current, config.Layers) is { } next)
        {
            Select(next.Id);
        }
    }

    /// <summary>直前の <see cref="SelectNext"/> の取り消し</summary>
    public void UndoSelectNext()
    {
        Update(() =>
        {
            SetManual(_selectionBeforeNext.ManualId);
            _automaticId = _selectionBeforeNext.AutomaticId;
            _isManualHeld = _automaticId is null;
        });
    }

    /// <summary>設定の復元後の初期化</summary>
    public void Reload()
    {
        _manualId = config.CurrentLayer;
        _automaticId = null;
        _onceId = null;
        _isManualHeld = false;
        _selectionBeforeNext = new LayerSelection(_manualId, null);
        Changed?.Invoke();
    }

    public void ChangeForegroundApp(string app)
    {
        if (string.Equals(app, _foregroundApp, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        _foregroundApp = app;
        _isManualHeld = false;
        Reevaluate();
    }

    /// <summary>自動切替の再判定</summary>
    public void Reevaluate()
    {
        Update(() => _automaticId = FindAutomatic()?.Id);
    }

    private Layer? Find(string? id)
    {
        return config.Layers.Find(layer => layer.Id == id);
    }

    private Layer? FindAutomatic()
    {
        if (!config.Settings.AutoSwitch || _foregroundApp is null || _isManualHeld || ManualLayer.Pinned)
        {
            return null;
        }

        return config.Layers.Find(layer => layer.Apps.Contains(_foregroundApp, StringComparer.OrdinalIgnoreCase));
    }

    private void SetManual(string id)
    {
        _manualId = id;
        config.CurrentLayer = id;
    }

    private void Update(Action change)
    {
        Layer before = Current;
        change();
        if (!ReferenceEquals(before, Current))
        {
            Changed?.Invoke();
        }
    }

    private sealed record LayerSelection(string ManualId, string? AutomaticId);
}
