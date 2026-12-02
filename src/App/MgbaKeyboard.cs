using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Input;

// Autor: Miquel Garrigo
internal static class MgbaKeyboard
{
    // Both SDL cores use GBAInputInfo. SDL's F13–F22 keycodes are consecutive.
    private const int SdlF13 = (1 << 30) | 104;
    private static readonly string[] Buttons = { "A", "B", "Start", "Select", "Right", "Left", "Up", "Down", "L", "R" };
    private const string Section = "[gba.input.SDLK]";
    private static readonly Regex KeyboardSection = new Regex(@"(?ms)^[ \t]*\[gba\.input\.SDLK\][ \t]*(?:\r?\n|\z).*?(?=^[ \t]*\[|\z)",
        RegexOptions.CultureInvariant);

    internal static Key Translate(Key key, PokemonPinballTitle title)
    {
        switch (key)
        {
            case Key.RightCtrl: case Key.Right: case Key.Space: case Key.Enter: return Key.F13;
            case Key.Back: return Key.F14;
            case Key.P: return Key.F15;
            case Key.D: return Key.F17;
            case Key.LeftCtrl: case Key.Left: return Key.F18;
            case Key.Up: return Key.F19;
            case Key.Down: return Key.F20;
            case Key.Q: return title == PokemonPinballTitle.Original ? Key.F14 : Key.F22;
            case Key.E: return title == PokemonPinballTitle.Original ? Key.F20 : Key.F21;
            case Key.Tab: return title == PokemonPinballTitle.Original ? Key.F16 : Key.None;
            default: return Key.None;
        }
    }

    internal static void Configure(string directory)
    {
        string path = Path.Combine(directory, "config.ini");
        string existing = File.Exists(path) ? File.ReadAllText(path) : "";
        var profile = new StringBuilder(Section).Append("\r\n");
        for (int i = 0; i < Buttons.Length; i++)
            profile.Append("key").Append(Buttons[i]).Append('=')
                .Append((SdlF13 + i).ToString(CultureInfo.InvariantCulture)).Append("\r\n");

        string retained = KeyboardSection.Replace(existing, "");
        if (retained.Length != 0 && !retained.EndsWith("\n", StringComparison.Ordinal)) retained += "\r\n";
        string configured = retained + profile.ToString();
        if (configured == existing) return;

        string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temporary, configured, new UTF8Encoding(false));
            if (File.Exists(path)) File.Replace(temporary, path, null);
            else File.Move(temporary, path);
        }
        finally { File.Delete(temporary); }
    }
}
