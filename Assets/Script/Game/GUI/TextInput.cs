using System;
using UnityEngine;

public enum InputResult { None, Changed, Submitted }

public class TextInput
{
    private const float RepeatDelay = 0.35f;
    private const float RepeatInterval = 0.04f;

    public string Text { get; private set; } = "";
    public int Cursor { get; private set; }
    private KeyCode _repeatKey = KeyCode.None;
    private float _nextRepeat;

    public void Set(string text)
    {
        Text = text ?? "";
        Cursor = Text.Length;
        _repeatKey = KeyCode.None;
    }

    public InputResult Update(Func<char, bool> allowChar, int maxLength)
    {
        bool changed = false;
        foreach (char c in Input.inputString)
        {
            if (c == '\b' || c == '\n' || c == '\r') continue;
            if (!allowChar(c) || Text.Length >= maxLength) continue;
            Text = Text.Insert(Cursor, c.ToString());
            Cursor++;
            changed = true;
        }

        bool ctrl = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl) ||
                    Input.GetKey(KeyCode.LeftCommand) || Input.GetKey(KeyCode.RightCommand);
        if (ctrl && Input.GetKeyDown(KeyCode.C))
        {
            GUIUtility.systemCopyBuffer = Text;
        }
        else if (ctrl && Input.GetKeyDown(KeyCode.V))
        {
            string clip = GUIUtility.systemCopyBuffer;
            if (!string.IsNullOrEmpty(clip))
            {
                foreach (char c in clip)
                {
                    if (c < ' ' || !allowChar(c) || Text.Length >= maxLength) continue;
                    Text = Text.Insert(Cursor, c.ToString());
                    Cursor++;
                    changed = true;
                }
            }
        }

        if (Repeat(KeyCode.Backspace) && Cursor > 0)
        {
            Text = Text.Remove(Cursor - 1, 1);
            Cursor--;
            changed = true;
        }
        if (Repeat(KeyCode.Delete) && Cursor < Text.Length)
        {
            Text = Text.Remove(Cursor, 1);
            changed = true;
        }
        if (Repeat(KeyCode.LeftArrow) && Cursor > 0)
        {
            Cursor--;
            changed = true;
        }
        if (Repeat(KeyCode.RightArrow) && Cursor < Text.Length)
        {
            Cursor++;
            changed = true;
        }
        if (Input.GetKeyDown(KeyCode.Home))
        {
            Cursor = 0;
            changed = true;
        }
        if (Input.GetKeyDown(KeyCode.End))
        {
            Cursor = Text.Length;
            changed = true;
        }

        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            return InputResult.Submitted;
        return changed ? InputResult.Changed : InputResult.None;
    }

    public string Render(char cursor = '\0')
    {
        if (cursor == '\0') return Text;
        return Text.Insert(Mathf.Clamp(Cursor, 0, Text.Length), cursor.ToString());
    }

    private bool Repeat(KeyCode key)
    {
        if (Input.GetKeyDown(key))
        {
            _repeatKey = key;
            _nextRepeat = Time.unscaledTime + RepeatDelay;
            return true;
        }
        if (!Input.GetKey(key))
        {
            if (_repeatKey == key) _repeatKey = KeyCode.None;
            return false;
        }
        if (_repeatKey != key || Time.unscaledTime < _nextRepeat) return false;
        _nextRepeat = Time.unscaledTime + RepeatInterval;
        return true;
    }
}
