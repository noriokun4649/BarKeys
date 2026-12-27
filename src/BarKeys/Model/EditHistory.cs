namespace BarKeys.Model;

/// <summary>設定の編集履歴</summary>
public sealed class EditHistory
{
    private const int MaxEntries = 200;
    private const int MergeIntervalMs = 1000;

    private readonly AppConfig _config;
    private readonly List<Entry> _undoEntries = [];
    private readonly List<Entry> _redoEntries = [];
    private string _currentState;
    private object? _mergeKey;
    private long _lastRecordedAt;

    public EditHistory(AppConfig config)
    {
        _config = config;
        _currentState = Capture();
    }

    public bool CanUndo => _undoEntries.Count > 0;

    public bool CanRedo => _redoEntries.Count > 0;

    /// <summary>現在のレイヤーを除く設定の複製</summary>
    public string Capture()
    {
        return ConfigSerializer.Serialize(new AppConfig { Settings = _config.Settings, Layers = _config.Layers });
    }

    /// <summary>変更の記録</summary>
    /// <param name="place">編集箇所</param>
    /// <param name="mergeKey">連続入力をまとめる単位。null は個別の記録</param>
    /// <param name="now">現在時刻</param>
    public void Record(EditPlace place, object? mergeKey, long now)
    {
        string state = Capture();
        if (state == _currentState)
        {
            return;
        }

        if (!CanMerge(mergeKey, now))
        {
            Push(new Entry(_currentState, place));
        }
        else if (_undoEntries[^1].State == state)
        {
            _undoEntries.RemoveAt(_undoEntries.Count - 1);
        }

        _redoEntries.Clear();
        _currentState = state;
        _mergeKey = mergeKey;
        _lastRecordedAt = now;
    }

    /// <summary>連続入力の区切り</summary>
    public void Seal()
    {
        _mergeKey = null;
    }

    public EditPlace? Undo()
    {
        return Move(_undoEntries, _redoEntries);
    }

    public EditPlace? Redo()
    {
        return Move(_redoEntries, _undoEntries);
    }

    /// <summary>指定状態への復帰</summary>
    public void RevertTo(string state, EditPlace place)
    {
        Apply(state);
        Record(place, null, 0);
    }

    private bool CanMerge(object? mergeKey, long now)
    {
        return CanUndo
            && mergeKey is not null
            && ReferenceEquals(mergeKey, _mergeKey)
            && now - _lastRecordedAt <= MergeIntervalMs;
    }

    private void Push(Entry entry)
    {
        _undoEntries.Add(entry);
        if (_undoEntries.Count > MaxEntries)
        {
            _undoEntries.RemoveAt(0);
        }
    }

    private EditPlace? Move(List<Entry> source, List<Entry> destination)
    {
        if (source.Count == 0)
        {
            return null;
        }

        Entry entry = source[^1];
        source.RemoveAt(source.Count - 1);
        destination.Add(new Entry(_currentState, entry.Place));
        Apply(entry.State);
        _currentState = entry.State;
        Seal();
        return entry.Place;
    }

    private void Apply(string state)
    {
        AppConfig restored = ConfigSerializer.Deserialize(state)!;
        restored.CurrentLayer = _config.CurrentLayer;
        _config.CopyFrom(restored);
    }

    private sealed record Entry(string State, EditPlace Place);
}
