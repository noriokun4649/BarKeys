using System.Runtime.CompilerServices;
using BarKeys.Model;

namespace BarKeys.Actions;

/// <summary>2つの動作の交互の選択</summary>
public sealed class ActionAlternator
{
    /// <summary>次に2つ目を実行する動作</summary>
    private readonly ConditionalWeakTable<KeyAction, object> _pending = [];

    /// <summary>今回実行する動作の選択と、次回分への切替</summary>
    public KeyAction Take(KeyAction action)
    {
        if (action.Alternate is not { IsSet: true } alternate)
        {
            return action;
        }

        if (_pending.Remove(action))
        {
            return alternate;
        }

        _pending.Add(action, action.Type);
        return action;
    }
}
