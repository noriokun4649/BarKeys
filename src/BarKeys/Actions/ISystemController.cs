using BarKeys.Model;

namespace BarKeys.Actions;

/// <summary>音、ウィンドウ、クリップボードの操作</summary>
public interface ISystemController
{
    string ReadClipboard();

    /// <summary>起動済みのアプリの前面表示</summary>
    /// <returns>対象のウィンドウの有無</returns>
    bool TryActivate(string target);

    /// <summary>すべてのマイクのミュートの切替</summary>
    /// <returns>切替後のミュートの有無</returns>
    bool ToggleMicrophone();

    /// <summary>音の出力先の切替</summary>
    /// <param name="deviceId">切替先。空文字は次の出力先</param>
    /// <returns>切替後の出力先の名前</returns>
    string SwitchOutput(string deviceId);

    /// <summary>前面のアプリの音量の変更</summary>
    /// <returns>変更後の状態の説明</returns>
    string ChangeAppVolume(AppVolumeChange change);
}
