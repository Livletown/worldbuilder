// KeyText.cs (subset 3.3 Interface)
//
// WHAT: keys written as text ("Ctrl+Shift+S"), read back, and written for
// people ("Page Up" instead of "PageUp", "," instead of "OemComma").
//
// WHY "Ctrl" AND THE MAC'S "Cmd" ARE THE SAME HERE: a shortcut is chosen
// once and works on both systems, so both count as Ctrl.

using System;
using System.Collections.Generic;
using Avalonia.Input;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Keys as text (see the file header).</summary>
public static class KeyText
{
    // Keys whose name in Avalonia is not what is written on the keyboard.
    private static readonly IReadOnlyDictionary<string, string> Words = new Dictionary<string, string>
    {
        ["OemComma"] = ",",
        ["OemPeriod"] = ".",
        ["OemPlus"] = "+",
        ["OemMinus"] = "-",
        ["PageUp"] = "Page Up",
        ["PageDown"] = "Page Down",
        ["Back"] = "Backspace",
        ["Escape"] = "Esc",
        ["Return"] = "Enter",
        ["Add"] = "+ (number pad)",
        ["Subtract"] = "- (number pad)",
    };

    /// <summary>Keys in the form the table uses: Cmd becomes Ctrl.</summary>
    /// <param name="key">The key.</param>
    /// <param name="modifiers">The keys held with it.</param>
    /// <returns>The keys together.</returns>
    public static KeyGesture Normal(Key key, KeyModifiers modifiers)
    {
        KeyModifiers kept = modifiers & (KeyModifiers.Shift | KeyModifiers.Alt);
        if ((modifiers & (KeyModifiers.Control | KeyModifiers.Meta)) != 0)
        {
            kept |= KeyModifiers.Control;
        }

        return new KeyGesture(key, kept);
    }

    /// <summary>Reads keys written as text.</summary>
    /// <param name="text">For example "Ctrl+S".</param>
    /// <returns>The keys, or null for "" and for a text that is not keys.</returns>
    public static KeyGesture? Read(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return null;
        }

        KeyModifiers modifiers = KeyModifiers.None;
        string[] parts = text.Split('+');
        for (int i = 0; i < parts.Length - 1; i++)
        {
            if (parts[i] == "Ctrl")
            {
                modifiers |= KeyModifiers.Control;
            }
            else if (parts[i] == "Shift")
            {
                modifiers |= KeyModifiers.Shift;
            }
            else if (parts[i] == "Alt")
            {
                modifiers |= KeyModifiers.Alt;
            }
            else
            {
                return null;
            }
        }

        return Enum.TryParse(parts[parts.Length - 1], out Key key) && Enum.IsDefined(key) ? new KeyGesture(key, modifiers) : null;
    }

    /// <summary>Writes keys as text that <see cref="Read"/> understands.</summary>
    /// <param name="keys">The keys.</param>
    /// <returns>For example "Ctrl+OemComma".</returns>
    public static string Write(KeyGesture keys)
    {
        ArgumentNullException.ThrowIfNull(keys);
        return Held(keys) + keys.Key;
    }

    /// <summary>Writes keys for people.</summary>
    /// <param name="text">Keys as text, for example "Ctrl+OemComma".</param>
    /// <returns>For example "Ctrl+,"; "" for no keys.</returns>
    public static string Describe(string text)
    {
        KeyGesture? keys = Read(text);
        if (keys == null)
        {
            return "";
        }

        string key = keys.Key.ToString();
        if (Words.TryGetValue(key, out string? words))
        {
            key = words;
        }
        else if (keys.Key >= Key.D0 && keys.Key <= Key.D9)
        {
            key = key.Substring(1);  // the digit keys are called "D0" to "D9"
        }

        return Held(keys) + key;
    }

    /// <summary>True for a key that cannot be a shortcut alone: Ctrl, Shift, Alt and the like.</summary>
    /// <param name="key">The key.</param>
    /// <returns>True when another key must follow.</returns>
    public static bool IsHeldKey(Key key)
    {
        return key == Key.LeftCtrl || key == Key.RightCtrl || key == Key.LeftShift || key == Key.RightShift
            || key == Key.LeftAlt || key == Key.RightAlt || key == Key.LWin || key == Key.RWin || key == Key.CapsLock || key == Key.None;
    }

    /// <summary>
    /// True for keys that must stay what they are when pressed alone (or with
    /// Shift): Space moves the view, Enter and Tab press and pass from one
    /// button to the next, the arrows move in lists.
    /// </summary>
    /// <param name="keys">The keys.</param>
    /// <returns>True when a shortcut cannot take them.</returns>
    public static bool IsReserved(KeyGesture keys)
    {
        ArgumentNullException.ThrowIfNull(keys);
        if ((keys.KeyModifiers & (KeyModifiers.Control | KeyModifiers.Alt)) != 0)
        {
            return false;
        }

        return keys.Key == Key.Space || keys.Key == Key.Enter || keys.Key == Key.Tab || keys.Key == Key.Escape
            || keys.Key == Key.Left || keys.Key == Key.Right || keys.Key == Key.Up || keys.Key == Key.Down;
    }

    // "Ctrl+Shift+" for the keys held.
    private static string Held(KeyGesture keys)
    {
        return ((keys.KeyModifiers & KeyModifiers.Control) != 0 ? "Ctrl+" : "")
            + ((keys.KeyModifiers & KeyModifiers.Alt) != 0 ? "Alt+" : "")
            + ((keys.KeyModifiers & KeyModifiers.Shift) != 0 ? "Shift+" : "");
    }
}
