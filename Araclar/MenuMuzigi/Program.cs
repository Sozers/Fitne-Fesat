// Fitne&Fesat ana menü: "Muzip" — Nihavend (Rast perdesinde), kıvrak Sofyan.
// Gerçek kanun notaları (Barış Bozkurt, CompMusic, CC0) ve bendir (Eren Ergen, CC0) ile çalınır.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

var inv = CultureInfo.InvariantCulture;
string dir = args[0];
string outPath = args[1];
double bpm = args.Length > 2 ? double.Parse(args[2], inv) : 104;
int seed = args.Length > 3 ? int.Parse(args[3]) : 5;
var rng = new Random(seed);
double Gauss(double s) { double u1 = 1 - rng.NextDouble(), u2 = rng.NextDouble(); return s * Math.Sqrt(-2 * Math.Log(u1)) * Math.Cos(2 * Math.PI * u2); }
double Rand(double a, double b) => a + (b - a) * rng.NextDouble();

var (kanun, Fs) = Wav.Read(Path.Combine(dir, "kanun_kromatik.wav"));
var (bendir, _) = Wav.Read(Path.Combine(dir, "bendir_dum_tek.wav"));

// --- Kanun örnekleri: güvenilir perdeler (yarım sese yakın, 53–79 arası).
var samples = new List<(double midi, int start, int len, double peak)>();
foreach (var line in File.ReadAllLines(Path.Combine(dir, "notalar.tsv")))
{
    var c = line.Split('\t');
    double t = double.Parse(c[1], inv), dur = double.Parse(c[2], inv), midi = double.Parse(c[4], inv), pk = double.Parse(c[5], inv);
    if (midi < 52.5 || midi > 79.5) continue;
    if (Math.Abs(midi - Math.Round(midi)) > 0.4) continue;
    if (Math.Abs(midi - 82.07) < 0.01) continue;
    samples.Add((midi, (int)(t * Fs) - (int)(0.004 * Fs), (int)(dur * Fs), pk));
}
Console.WriteLine("örnekler: " + string.Join(" ", samples.Select(s => s.midi.ToString("F2", inv))));

// --- Bendir: iki vuruşu ayır (düm ve tek).
var hits = new List<int>();
{
    int hop = 220; double prev = 1e-4;
    for (int f = 1; f * hop + hop < bendir.Length; f++)
    {
        double s = 0; for (int i = 0; i < hop; i++) s += bendir[f * hop + i] * bendir[f * hop + i];
        double e = Math.Sqrt(s / hop);
        if (e / prev > 3 && e > 0.02 && (hits.Count == 0 || f * hop - hits[^1] > Fs / 5)) hits.Add(Math.Max(0, f * hop - 60));
        prev = 0.7 * prev + 0.3 * e + 1e-5;
    }
}
Console.WriteLine("bendir vuruşları: " + string.Join(", ", hits.Select(h => (h / (double)Fs).ToString("F3", inv))));
int dumAt = hits[0], tekAt = hits.Count > 1 ? hits[1] : hits[0];
int dumLen = (hits.Count > 1 ? hits[1] - hits[0] : Fs / 2), tekLen = Math.Min(bendir.Length - tekAt, Fs / 2);

// --- Ezgi. Nota adları: G3 Bb4 F#4 ...; "r" sus. Süre vuruş cinsinden.
//     "^" çarpma (üst komşudan hızlı giriş), "=" alt oktavla birlikte (kanunun iki el oktavı), "!" vurgulu.
string[] A =
{
    "G4= .5 D4 .5 G4 .5 A4 .5 Bb4! 1 A4 .5 G4 .5",
    "F#4 .5 G4 .5 A4 .5 F#4 .5 D4= 1 r 1",
    "G4 .5 D4 .5 G4 .5 A4 .5 Bb4 .5 C5 .5 D5! 1",
    "C5 .25 Bb4 .25 A4 .5 Bb4 .5 G4 .5 A4 1 r .5 D4 .5",
};
string[] B =
{
    "D5 .5 r .5 D5 .5 r .5 C5 .5 Bb4 .5 A4^ 1",
    "Bb4 .5 r .5 Bb4 .5 r .5 A4 .5 G4 .5 F#4^ 1",
    "G4 .5 A4 .5 Bb4 .5 G4 .5 A4 .5 F#4 .5 D4 .5 Eb4 .5",
    "D4 .25 Eb4 .25 D4 .25 C4 .25 Bb3 .5 A3 .5 G3= 1 r 1",
};
string[] A2 =
{
    "G4= .5 D4 .5 G4 .5 A4 .5 Bb4^ 1 A4 .5 G4 .5",
    "F#4 .5 G4 .5 A4 .5 F#4 .5 D4= 1 r .5 D4 .5",
    "G4 .5 D4 .5 G4 .5 A4 .5 Bb4 .5 C5 .5 D5= 1",
    "Eb5 .25 D5 .25 C5 .5 Bb4 .5 A4 .5 G4^ 1 r .5 D4 .5",
};
string[] B2 =
{
    "D5 .5 r .5 D5 .5 r .5 C5 .5 Bb4 .5 A4^ 1",
    "Bb4 .5 r .5 Bb4 .5 r .5 A4 .5 G4 .5 F#4 1",
    "G4 .5 A4 .5 Bb4 .5 G4 .5 F#4 .5 G4 .5 D4 .5 F#4 .5",
    "G4= 1 r 1 D4 .5 r .5 F#4 .5 D4 .5",   // döngü: Re–Fa# ile başa, Sol'e bağlanır
};
var bars = A.Concat(B).Concat(A2).Concat(B2).ToArray();
var noDrumBeats = new HashSet<(int bar, double beat)>();

double beat = 60.0 / bpm;
// Döngü: tempo sabit, sonda yavaşlama yok. Pad: başa düşen süslemeler için boşluk.
const double Pad = 0.5;
double BeatTime(double pos) => Pad + pos * beat;

double loopSec = bars.Length * 4 * beat;
double total = Pad + loopSec + 3.0;
int len = (int)(total * Fs);
var L = new double[len];
var R = new double[len];

int Midi(string n)
{
    string[] names = { "C", "C#", "D", "Eb", "E", "F", "F#", "G", "G#", "A", "Bb", "B" };
    string pc = n.Substring(0, n.Length - 1);
    int oct = n[^1] - '0';
    return 12 * (oct + 1) + Array.IndexOf(names, pc);
}
int Upper(int m)
{
    // Nihavend dizisinde bir üst perde (G A Bb C D Eb F# G).
    int[] sc = { 7, 9, 10, 0, 2, 3, 6 };
    for (int k = 1; k <= 3; k++) if (sc.Contains((m + k) % 12)) return m + k;
    return m + 2;
}

void Play(double t0, int midi, double amp, double ring, double pan)
{
    var s = samples.OrderBy(q => Math.Abs(q.midi - midi)).First();
    double ratio = Math.Pow(2, (midi - s.midi) / 12.0);
    double norm = 0.35 / s.peak;
    int start = (int)(t0 * Fs);
    int n = (int)((ring + 0.12) * Fs);
    // Yumuşak mızrap: ilk 50 ms'de tiz darbe alçak geçirenle törpülenir, 7 ms'lik yumuşak giriş.
    double lp1 = 0, lp2 = 0, k1 = 1 - Math.Exp(-2 * Math.PI * 2200 / Fs);
    for (int i = 0; i < n && start + i < len; i++)
    {
        double srcPos = i * ratio;
        if (srcPos >= s.len - 2) break;
        double raw = Hermite(kanun, s.start + srcPos);
        lp1 += k1 * (raw - lp1); lp2 += k1 * (lp1 - lp2);
        double t = (double)i / Fs;
        double w = Math.Min(1, t / 0.05);
        double v = (1 - w) * lp2 + w * raw;
        v *= Math.Min(1, t / 0.007);
        double env = t < ring ? 1 : Math.Exp(-(t - ring) / 0.035);   // parmakla susturma
        if (start + i < 0) continue;
        double o = v * norm * amp * env;
        L[start + i] += o * Math.Cos(pan * Math.PI / 2);
        R[start + i] += o * Math.Sin(pan * Math.PI / 2);
    }
}

double pos = 0;
for (int b = 0; b < bars.Length; b++)
{
    var p = bars[b].Split(' ', StringSplitOptions.RemoveEmptyEntries);
    for (int i = 0; i < p.Length; i += 2)
    {
        double beats = double.Parse(p[i + 1].StartsWith(".") ? "0" + p[i + 1] : p[i + 1], inv);
        string tok = p[i];
        if (tok != "r")
        {
            bool oct = tok.Contains('='), grace = tok.Contains('^'), acc = tok.Contains('!');
            int m = Midi(tok.TrimEnd('=', '^', '!'));
            double inBeat = pos % 1;
            double swing = inBeat > 0.4 && inBeat < 0.6 ? 0.035 * beat : 0;   // ikinci sekizlik biraz geç: zıplayan his
            double t = BeatTime(pos) + swing + Gauss(0.008);
            double accent = pos % 4 == 0 ? 1.0 : pos % 1 == 0 ? 0.9 : 0.8;
            double amp = accent * (acc ? 1.08 : 1.0) * Rand(0.9, 1.04);
            // Kesik çalış: kısa notalar susturulur, uzunlar biraz tınlar.
            double ring = beats <= 0.5 ? beats * beat * Rand(0.55, 0.75) : beats * beat * 0.9 + 0.15;
            if (grace)
            {
                Play(t - 0.055, Upper(m), amp * 0.55, 0.05, 0.5);
            }
            Play(t, m, amp, ring, Rand(0.45, 0.55));
            if (oct && m - 12 >= 50) Play(t + Rand(-0.008, 0.012), m - 12, amp * 0.5, ring, 0.4);
        }
        pos += beats;
    }
}

// --- Bendir: 3. ölçüden sonra, hafif. Düm 1'de, tek 3'te, göz kırpan tek 4.5'te.
// Her vuruş biraz farklı: el deride farklı yere değer (perde ±%3), güç değişir.
void Drum(double t0, bool dum, double amp)
{
    int src = dum ? dumAt : tekAt, n = dum ? dumLen : tekLen;
    double rate = Rand(0.97, 1.03);
    int start = (int)(t0 * Fs);
    for (int i = 0; start + i < len; i++)
    {
        double sp = i * rate;
        if (sp >= n - 2) break;
        double fade = sp > n - 400 ? (n - sp) / 400.0 : 1;
        double o = Hermite(bendir, src + sp) * amp * fade;
        if (start + i < 0) continue;
        L[start + i] += o * 0.45;
        R[start + i] += o * 0.55;
    }
}
// Kıvrak Sofyan: düm 1'de, tek 3 ve 4'te; araya hafif parmak dokunuşları.
// Susulan ölçülerde bendir de takılır: 4. vuruşta ikinci düm.
for (int b = 0; b < bars.Length; b++)
{
    double bb = b * 4;
    bool restBar = bars[b].Contains(" r 1");
    bool phraseEnd = b % 4 == 3;
    double D(double s = 0.006) => Gauss(s);
    Drum(BeatTime(bb) + D(), true, 0.5 * Rand(0.92, 1.05));
    if (rng.NextDouble() < 0.6) Drum(BeatTime(bb + 1.5) + D(), false, 0.09 * Rand(0.7, 1.1));
    Drum(BeatTime(bb + 2) + D(), false, 0.32 * Rand(0.88, 1.05));
    if (restBar) Drum(BeatTime(bb + 3) + D(), true, 0.3 * Rand(0.9, 1.05));
    else Drum(BeatTime(bb + 3) + D(), false, 0.24 * Rand(0.85, 1.05));
    Drum(BeatTime(bb + 3.5) + D(), false, 0.17 * Rand(0.8, 1.1));
    if (phraseEnd) Drum(BeatTime(bb + 3.75) + D(0.004), false, 0.12 * Rand(0.8, 1.1));
}

// Tiz parlaklığı biraz al: menüde kulağı yormasın.
{ double a = 1 - Math.Exp(-2 * Math.PI * 7000 / Fs), zl = 0, zr = 0; for (int i = 0; i < len; i++) { zl += a * (L[i] - zl); zr += a * (R[i] - zr); L[i] = zl; R[i] = zr; } }
// --- Hafif oda yankısı (FDN).
int[] dl = { 1433, 1601, 1867, 2053, 2251, 2399, 2617, 2797 };
double rt60 = 1.1;
var fb = dl.Select(d => Math.Pow(10, -3.0 * d / (rt60 * Fs))).ToArray();
var bufs = dl.Select(d => new double[d]).ToArray();
var idx = new int[8]; var lps = new double[8];
var wl = new double[len]; var wr = new double[len];
int pre = (int)(0.012 * Fs);
for (int i = 0; i < len; i++)
{
    int j = i - pre;
    double inp = j >= 0 ? (L[j] + R[j]) * 0.5 : 0;
    var o = new double[8]; double sum = 0;
    for (int k = 0; k < 8; k++) { o[k] = bufs[k][idx[k]]; lps[k] = 0.6 * o[k] + 0.4 * lps[k]; sum += lps[k]; }
    sum *= 0.25;
    for (int k = 0; k < 8; k++) { bufs[k][idx[k]] = inp * 0.35 + fb[k] * (lps[k] - sum); idx[k] = (idx[k] + 1) % dl[k]; }
    wl[i] = o[0] - o[2] + o[4] - o[6] + 0.5 * o[1];
    wr[i] = o[1] - o[3] + o[5] - o[7] + 0.5 * o[2];
}
for (int i = 0; i < len; i++) { L[i] += wl[i] * 0.2; R[i] += wr[i] * 0.2; }

// Döngüye katla: sondaki tınlama ve yankı kuyruğu başa, baştaki süslemeler sona eklenir.
int loopN = (int)Math.Round(loopSec * Fs);
int padN = (int)(Pad * Fs);
var LL = new double[loopN];
var RR = new double[loopN];
for (int j = 0; j < len; j++)
{
    int k = ((j - padN) % loopN + loopN) % loopN;
    LL[k] += L[j]; RR[k] += R[j];
}
double peak = 0;
for (int i = 0; i < loopN; i++) peak = Math.Max(peak, Math.Max(Math.Abs(LL[i]), Math.Abs(RR[i])));
double g = 0.7 / peak;
Wav.Write(outPath, LL, RR, Fs, g, 0);
// Oyun için tek kanal (telefon hoparlörü; dosya yarı boyutta).
var MM = LL.Select((v, i) => (v + RR[i]) * 0.5).ToArray();
Wav.Write(Path.ChangeExtension(outPath, null) + "_mono.wav", MM, null, Fs, g, 0);
L = LL; R = RR; len = loopN;
// Dikiş denetimi: son ve ilk örnekler arasındaki sıçrama.
Console.WriteLine($"dikiş: son {LL[^1] * g:F4} ilk {LL[0] * g:F4}, döngü {loopSec:F3} sn");
var rms = new List<string>();
for (int s = 0; s + 1 <= len / Fs; s++) { double sm = 0; for (int i = s * Fs; i < (s + 1) * Fs; i++) sm += L[i] * L[i] * g * g; rms.Add(Math.Sqrt(sm / Fs).ToString("F2", inv)); }
Console.WriteLine($"{outPath}: {total:F1} sn\nRMS/sn: {string.Join(" ", rms)}");

static double Hermite(double[] y, double pos)
{
    int i = (int)Math.Floor(pos); double fr = pos - i;
    double ym1 = y[Math.Max(0, i - 1)], y0 = y[i], y1 = y[Math.Min(y.Length - 1, i + 1)], y2 = y[Math.Min(y.Length - 1, i + 2)];
    double c1 = 0.5 * (y1 - ym1), c2 = ym1 - 2.5 * y0 + 2 * y1 - 0.5 * y2, c3 = 0.5 * (y2 - ym1) + 1.5 * (y0 - y1);
    return ((c3 * fr + c2) * fr + c1) * fr + y0;
}

static class Wav
{
    public static (double[] x, int fs) Read(string p)
    {
        var b = File.ReadAllBytes(p);
        int ch = BitConverter.ToInt16(b, 22), fs = BitConverter.ToInt32(b, 24);
        int n = (b.Length - 44) / 2 / ch;
        var x = new double[n];
        for (int i = 0; i < n; i++) { double s = 0; for (int c = 0; c < ch; c++) s += BitConverter.ToInt16(b, 44 + 2 * (i * ch + c)); x[i] = s / ch / 32768.0; }
        return (x, fs);
    }
    public static void Write(string p, double[] L, double[] R, int fs, double g, int fadeOut)
    {
        using var w = new BinaryWriter(File.Create(p));
        int ch = R == null ? 1 : 2;
        int len = L.Length, bytes = len * 2 * ch;
        w.Write("RIFF"u8); w.Write(36 + bytes); w.Write("WAVE"u8);
        w.Write("fmt "u8); w.Write(16); w.Write((short)1); w.Write((short)ch); w.Write(fs); w.Write(fs * 2 * ch); w.Write((short)(2 * ch)); w.Write((short)16);
        w.Write("data"u8); w.Write(bytes);
        for (int i = 0; i < len; i++)
        {
            double e = fadeOut > 0 && i > len - fadeOut ? (double)(len - i) / fadeOut : 1;
            w.Write((short)Math.Round(Math.Clamp(L[i] * g * e, -1, 1) * 32767));
            if (R != null) w.Write((short)Math.Round(Math.Clamp(R[i] * g * e, -1, 1) * 32767));
        }
    }
}
