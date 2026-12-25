// Settings and the pitch wording, matching the Mac app (mac/Sources/PitchTap/Params.swift).
using System;
using System.Collections.Generic;
using Microsoft.Win32;

namespace PitchTap
{
    class Preset
    {
        public string Name, Hint;
        public int Semitones;
        public Preset(string name, int semitones, string hint) { Name = name; Semitones = semitones; Hint = hint; }
    }

    class Model
    {
        public const string Version = BuildInfo.Version;
        public const string LikeUrl = "https://gkudva96.github.io/pitchtap/#like";

        public static readonly KeyValuePair<string, int>[] Tunings = {
            Tuning("Standard (A = 440 Hz)", 0), Tuning("A = 432 Hz", -32), Tuning("A = 442 Hz", 8), Tuning("A = 443 Hz", 12),
            Tuning("From A = 432 Hz to 440", 32), Tuning("From A = 442 Hz to 440", -8), Tuning("From A = 443 Hz to 440", -12),
        };
        static KeyValuePair<string, int> Tuning(string name, int cents) { return new KeyValuePair<string, int>(name, cents); }

        public static readonly Preset[] Winds = {
            new Preset("Trumpet, clarinet, soprano or tenor sax (B♭)", -2,
                "Trumpet, clarinet, soprano or tenor sax (B♭): play sheet music written for piano, voice or guitar exactly as written (concert pitch)."),
            new Preset("Alto or baritone sax (E♭)", 3,
                "Alto or baritone sax (E♭): play sheet music written for piano, voice or guitar exactly as written (concert pitch)."),
            new Preset("French horn (F)", 5,
                "French horn (F): play sheet music written for piano, voice or guitar exactly as written (concert pitch)."),
        };
        public static readonly Preset[] Others = {
            new Preset("Guitar tuned down a half step", -1,
                "Guitar tuned down a half step: play songs in normal tuning with their usual chord shapes."),
            new Preset("Baroque instrument (A = 415 Hz)", -1,
                "Baroque instrument at A = 415 Hz: play along with modern recordings (A = 440)."),
            new Preset("Baroque recording → modern instrument", 1,
                "Baroque recording at A = 415 Hz: play along on a modern instrument (A = 440)."),
        };

        readonly Engine engine;
        public bool Enabled, Original;
        public int Semitones, Cents;
        public string Source = ""; // process name; "" = all system audio
        public event Action Changed;

        const string Key = @"Software\PitchTap";

        public Model(Engine engine)
        {
            this.engine = engine;
            using (var k = Registry.CurrentUser.CreateSubKey(Key))
            {
                Enabled = (int)k.GetValue("enabled", 0) == 1;
                Semitones = Clamp((int)k.GetValue("semitones", 0), 12);
                Cents = Clamp((int)k.GetValue("cents", 0), 50);
                Source = (string)k.GetValue("source", "");
            }
            Apply();
        }

        static int Clamp(int v, int max) { return Math.Max(-max, Math.Min(max, v)); }

        void Apply()
        {
            engine.SetSemitones(Original ? 0 : Semitones + Cents / 100f);
            engine.SetSource(Source);
            engine.SetEnabled(Enabled);
        }

        void Commit()
        {
            if (!Enabled) Original = false;
            using (var k = Registry.CurrentUser.CreateSubKey(Key))
            {
                k.SetValue("enabled", Enabled ? 1 : 0);
                k.SetValue("semitones", Semitones);
                k.SetValue("cents", Cents);
                k.SetValue("source", Source);
            }
            Apply();
            if (Changed != null) Changed();
        }

        public void SetEnabled(bool on) { Enabled = on; Commit(); }
        public void SetSource(string exe) { Source = exe; Commit(); }
        public void SetOriginal(bool on) { Original = on && Enabled; Commit(); }
        public void SetSemitones(int v) { Semitones = Clamp(v, 12); Original = false; Commit(); }
        public void SetCents(int v) { Cents = Clamp(v, 50); Commit(); }
        /// Like the shortcuts: changing the key also switches PitchTap on.
        public void Nudge(int step) { Enabled = true; SetSemitones(Semitones + step); }
        public void Play(Preset preset) { Enabled = true; SetSemitones(preset.Semitones); }
        public void Reset() { Original = false; Semitones = 0; Cents = 0; Commit(); }

        public static string Signed(int v) { return v > 0 ? "+" + v : v < 0 ? "−" + (-v) : "0"; }

        public string Description
        {
            get
            {
                if (Semitones == 0) return Cents == 0 ? "Original key" : "Original key, fine-tuned";
                string[] intervals = { "", "Half step", "Whole step", "Minor 3rd", "Major 3rd", "4th", "Tritone", "5th",
                    "Minor 6th", "Major 6th", "Minor 7th", "Major 7th", "Octave" };
                string text = intervals[Math.Abs(Semitones)] + (Semitones > 0 ? " up" : " down");
                return Cents == 0 ? text : "≈ " + text;
            }
        }

        /// The capo / retuning line for fretted instruments, then any play-along preset with this shift.
        public string Hint
        {
            get
            {
                var lines = new List<string>();
                int fret = (Semitones % 12 + 12) % 12;
                if (Cents == 0 && fret != 0)
                    lines.Add("Playing along on guitar, ukulele or another fretted instrument: " + (fret <= 7
                        ? "capo " + fret + " with the original chord shapes."
                        : "tune down " + (12 - fret) + " semitone" + (fret == 11 ? "" : "s") + " and use the original chord shapes."));
                foreach (var list in new[] { Winds, Others })
                    foreach (var p in list)
                        if (p.Semitones == Semitones) lines.Add(p.Hint);
                return lines.Count == 0 ? null : string.Join("\n\n", lines);
            }
        }
    }
}
