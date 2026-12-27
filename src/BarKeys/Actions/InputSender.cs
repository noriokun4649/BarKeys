using System.Runtime.CompilerServices;
using BarKeys.Interop;

namespace BarKeys.Actions;

/// <summary>SendInput による入力の送信</summary>
public sealed class InputSender : IInputSender
{
    private const int TextChunkLength = 100;

    /// <summary>受信側の取りこぼし防止用の間隔</summary>
    private static readonly TimeSpan s_textChunkInterval = TimeSpan.FromMilliseconds(5);

    public void Key(int virtualKey, bool isDown)
    {
        Send([CreateKeyInput(virtualKey, isDown)]);
    }

    public void Chord(IReadOnlyList<int> virtualKeys)
    {
        IEnumerable<NativeMethods.Input> presses = virtualKeys.Select(key => CreateKeyInput(key, true));
        IEnumerable<NativeMethods.Input> releases = virtualKeys.Reverse().Select(key => CreateKeyInput(key, false));
        Send([.. presses, .. releases]);
    }

    public void Text(string text)
    {
        foreach (char[] chunk in text.ReplaceLineEndings("\n").Chunk(TextChunkLength))
        {
            Send([.. chunk.SelectMany(CreateCharacterInputs)]);
            Thread.Sleep(s_textChunkInterval);
        }
    }

    public void Click(bool isRight)
    {
        if (isRight)
        {
            Send([CreateMouseInput(NativeMethods.MouseEventFlags.RightDown), CreateMouseInput(NativeMethods.MouseEventFlags.RightUp)]);
            return;
        }

        Send([CreateMouseInput(NativeMethods.MouseEventFlags.LeftDown), CreateMouseInput(NativeMethods.MouseEventFlags.LeftUp)]);
    }

    private static bool IsExtendedKey(int virtualKey)
    {
        return virtualKey
            is (>= VirtualKeys.PageUp and <= VirtualKeys.Down)
            or VirtualKeys.PrintScreen
            or VirtualKeys.Insert
            or VirtualKeys.Delete
            or VirtualKeys.LeftWin
            or VirtualKeys.RightWin
            or VirtualKeys.Menu
            or VirtualKeys.Divide
            or VirtualKeys.NumLock
            or VirtualKeys.RightControl
            or VirtualKeys.RightAlt
            or (>= VirtualKeys.BrowserBack and <= VirtualKeys.LaunchApp2);
    }

    private static NativeMethods.Input CreateKeyInput(int virtualKey, bool isDown)
    {
        NativeMethods.KeyEventFlags flags = NativeMethods.KeyEventFlags.None;
        if (IsExtendedKey(virtualKey))
        {
            flags |= NativeMethods.KeyEventFlags.ExtendedKey;
        }

        if (!isDown)
        {
            flags |= NativeMethods.KeyEventFlags.KeyUp;
        }

        uint scanCode = NativeMethods.MapVirtualKey((uint)virtualKey, NativeMethods.MapVirtualKeyToScanCode);
        return CreateKeyboardInput((ushort)virtualKey, (ushort)scanCode, flags);
    }

    private static NativeMethods.Input[] CreateCharacterInputs(char character)
    {
        switch (character)
        {
            case '\n':
                return [CreateKeyInput(VirtualKeys.Enter, true), CreateKeyInput(VirtualKeys.Enter, false)];
            case '\t':
                return [CreateKeyInput(VirtualKeys.Tab, true), CreateKeyInput(VirtualKeys.Tab, false)];
            default:
                return
                [
                    CreateKeyboardInput(VirtualKeys.None, character, NativeMethods.KeyEventFlags.Unicode),
                    CreateKeyboardInput(
                        VirtualKeys.None,
                        character,
                        NativeMethods.KeyEventFlags.Unicode | NativeMethods.KeyEventFlags.KeyUp),
                ];
        }
    }

    private static NativeMethods.Input CreateKeyboardInput(ushort virtualKey, ushort scanCode, NativeMethods.KeyEventFlags flags)
    {
        return new NativeMethods.Input
        {
            Type = NativeMethods.InputType.Keyboard,
            Data = new NativeMethods.InputUnion
            {
                Keyboard = new NativeMethods.KeyboardInput
                {
                    VirtualKey = virtualKey,
                    ScanCode = scanCode,
                    Flags = flags,
                },
            },
        };
    }

    private static NativeMethods.Input CreateMouseInput(NativeMethods.MouseEventFlags flags)
    {
        return new NativeMethods.Input
        {
            Type = NativeMethods.InputType.Mouse,
            Data = new NativeMethods.InputUnion
            {
                Mouse = new NativeMethods.MouseInput { Flags = flags },
            },
        };
    }

    private static void Send(NativeMethods.Input[] inputs)
    {
        uint sent = NativeMethods.SendInput((uint)inputs.Length, inputs, Unsafe.SizeOf<NativeMethods.Input>());
        if (sent != inputs.Length)
        {
            throw new InvalidOperationException("キー入力を送れませんでした。管理者権限のアプリが前面にある可能性があります。");
        }
    }
}
