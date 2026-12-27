using BarKeys.Device;

namespace BarKeys.Model;

/// <summary>編集箇所</summary>
public sealed record EditPlace(string LayerId, int KeyIndex, Gesture Gesture, int TabIndex);
