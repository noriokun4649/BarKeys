namespace BarKeys.Device;

/// <summary>判定対象の触れ方</summary>
public readonly record struct GestureCapabilities(bool CanDoubleTap, bool CanHold);
