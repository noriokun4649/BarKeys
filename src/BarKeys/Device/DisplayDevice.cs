namespace BarKeys.Device;

/// <summary>接続中のディスプレイ</summary>
/// <param name="Id">接続し直しても変わらない識別子</param>
/// <param name="ScreenName">Windows が割り当てる画面の名前。接続のたびに変化</param>
/// <param name="Name">機種名</param>
public sealed record DisplayDevice(string Id, string ScreenName, string Name);
